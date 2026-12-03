# Архитектурная спецификация базы материалов (C#)

## 1. Общие принципы проектирования

Система предназначена для использования в неявных конечно-элементных и конечно-объемных решателях (FEM / FVM). Ключевые требования к реализации:
1. **Zero-Allocation в горячих циклах:** Состояния среды передаются по ссылке в виде класса.
2. **Data-Oriented индексация фаз:** Строковые имена фаз (`PhaseNames`) хранятся только в паспорте материала как метаданные. Во время расчета все массивы свойств и долей фаз выровнены по целочисленным индексам (`0..N-1`), что обеспечивает прямой доступ к памяти за $O(1)$ без словарей.
3. **Потокобезопасность (Thread-Safety):** Все объекты материалов, свойств и моделей являются неизменяемыми (immutable) после инициализации. Один экземпляр материала безопасно опрашивается из множества параллельных потоков (`Parallel.For`).

---

## 2. Уровень 0: Базовые перечисления и структуры состояний

### Перечисления (Enums)
```csharp
public enum ExtrapolationMode
{
    Clamp,      // Ограничение граничным значением таблицы (по умолчанию)
    Linear,     // Линейная экстраполяция по крайнему интервалу
    ThrowError  // Выброс исключения при выходе за пределы сетки
}

public enum MixingRuleType
{
    LinearVoigt,    // Линейное взвешивание: sum(w_i * P_i) (по умолчанию)
    InverseReuss,   // Обратное взвешивание: 1 / sum(w_i / P_i)
    Logarithmic     // Логарифмическое смешивание: exp(sum(w_i * ln(P_i)))
}
```

### Структуры состояния (States) и откликов (Responses)
* **`readonly struct FluidState`** — состояние газа или жидкости.
  * `double Temperature { get; }` ($T$, К)
  * `double Pressure { get; }` ($P$, Па)
* **`readonly struct RheologicalState`** — состояние для расчета вязкости флюида.
  * `FluidState Fluid { get; }`
  * `double ShearRate { get; }` ($\dot{\gamma}$, скорость сдвига, $\text{с}^{-1}$)
* **`readonly struct ViscosityResponse`** — отклик реологической модели.
  * `double EffectiveViscosity { get; }` ($\mu_{\text{eff}}$, $\text{Па}\cdot\text{с}$)
  * `double ShearRateDerivative { get; }` ($\partial \mu_{\text{eff}} / \partial \dot{\gamma}$)
* **`readonly ref struct SolidState`** — состояние твердого тела в точке интегрирования.
  * `double Temperature { get; }` ($T$, К)
  * `ReadOnlySpan<double> PhaseFractions { get; }` (срез долей фаз длиной `PhaseCount`)
  * `double GrainSize { get; }` ($d$, средний размер зерна, мкм)
* **`readonly ref struct PlasticState`** — состояние в точке Гаусса для расчета пластичности.
  * `double Temperature { get; }`
  * `double EquivalentPlasticStrain { get; }` ($\bar{\varepsilon}_p$)
  * `double EquivalentPlasticStrainRate { get; }` ($\dot{\bar{\varepsilon}}_p$)
  * `double GrainSize { get; }` ($d$, для учета эффекта Холла-Петча)
  * `ReadOnlySpan<double> PhaseFractions { get; }`
* **`readonly struct HardeningResponse`** — отклик модели упрочнения для сборки Якобиана.
  * `double YieldStress { get; }` ($\sigma_y$, Па)
  * `double HardeningModulus { get; }` ($\partial \sigma_y / \partial \bar{\varepsilon}_p$)
  * `double ThermalSoftening { get; }` ($\partial \sigma_y / \partial T$)

---

## 3. Уровень 1: Вычислительная математика (Core Math)

Чистый математический слой без привязки к физическим сущностям.

### `sealed class LookupTable1D`
* **Поля:** `double[] _xGrid`, `double[] _values`, `ExtrapolationMode _extrapolation`.
* **Методы:**
  * `double Interpolate(double x)`
  * `(double Value, double Derivative) InterpolateWithDerivative(double x)`

### `sealed class LookupTable2D`
* **Поля:** `double[] _xGrid`, `double[] _yGrid`, `double[] _flatValues` (плоский 1D-массив для локальности кэша CPU), `ExtrapolationMode _extrapolation`.
* **Методы:**
  * `double Interpolate(double x, double y)`
  * `(double Value, double dX, double dY) InterpolateWithDerivatives(double x, double y)`

---

## 4. Уровень 2: Универсальные свойства (Properties)

```csharp
public delegate double AxisExtractor<TState>(in TState state);

public interface IProperty<TState>
{
    double GetValue(in TState state);
    (double Value, double Derivative) GetValueAndDerivative(in TState state);
}
```

### Реализации `IProperty<TState>`
1. **`sealed class ConstantProperty<TState> : IProperty<TState>`** — возвращает константу и производную `0.0`.
2. **`sealed class FunctionProperty<TState> : IProperty<TState>`** — вычисляет значение и производную по аналитическим делегатам (`Func<TState, double>`).
3. **`sealed class Tabulated1DProperty<TState> : IProperty<TState>`** — извлекает ось X из `TState` и обращается к `LookupTable1D`.
4. **`sealed class Tabulated2DProperty<TState> : IProperty<TState>`** — извлекает оси X и Y из `TState` и обращается к `LookupTable2D`.

---

## 5. Уровень 3: Физические модели

### 5.1. Многофазные свойства среды (Уровень 3а)
* **Интерфейс `IMixingRule`:** `double Mix(ReadOnlySpan<double> values, ReadOnlySpan<double> fractions)`
* **Реализации:** `LinearMixingRule`, `InverseMixingRule`, `LogarithmicMixingRule`.
* **`sealed class MultiPhaseProperty : IProperty<SolidState>`**
  * **Поля:** `IProperty<double>[] _phaseProperties` (зависимость каждой фазы от $T$), `IMixingRule _mixingRule`.
  * **Методы:** `GetValue(in SolidState state)`, `GetValueAndDerivative(in SolidState state)`.

### 5.2. Металлургические реакции и микроструктура (Уровень 3б)
* **Интерфейс `IPhaseTransformation`**
  * `int SourcePhaseIndex { get; }`
  * `int TargetPhaseIndex { get; }`
  * `double ComputeNewFraction(in SolidState state, double dt)`
* **Реализации кинетики:**
  * **`AvramiTransformation`** — диффузионные превращения (правило аддитивности Шейля + уравнение JMAK; коэффициенты $k, n, f_{\text{eq}}$ заданы через `IProperty<double>`).
  * **`KoistinenMarburgerTransformation`** — бездиффузионное мартенситное превращение ($M_s, \alpha$ заданы через `IProperty<double>`).
* **Эволюция зерна и постпроцессинг:**
  * **`interface IGrainGrowthModel`** — `double ComputeNewGrainSize(double currentGrainSize, double temperature, double dt)` (закон Аррениуса / Бекка).
  * **`interface IHardnessModel`** — `double EvaluateHardness(in SolidState state, double coolingRateAt700C = 0.0)` (прогноз твердости HRC/HV/HB по фазам, хим. составу и скорости охлаждения).

### 5.3. Пластическое поведение твердых тел (Уровень 3в)
* **Интерфейс `IHardeningModel`:** `HardeningResponse Evaluate(in PlasticState state)`
* **Реализации:**
  * **`AnalyticalHardeningModel`** — законы Свифта, Холломона, Джонсона-Кука (параметры модели зависят от $T$ через `IProperty<double>`).
  * **`MultiPhaseTabulatedHardening`** — массив 2D-таблиц `LookupTable2D[]` (кривые течения $\bar{\varepsilon}_p \times T$ для каждой фазы) + `IMixingRule`.

### 5.4. Реология жидкостей и газов (Уровень 3г)
* **Интерфейс `IViscosityModel`:** `ViscosityResponse Evaluate(in RheologicalState state)`
* **Реализации:**
  * **`NewtonianViscosityModel`** — адаптер для газов и ньютоновских жидкостей поверх `IProperty<FluidState>` (константа, формула Сазерленда или 1D/2D таблица; `ShearRateDerivative = 0.0`).
  * **`PowerLawViscosityModel`** — степенной закон Оствальда-де Ваале ($K(T, P)$, $n(T, P)$ и порог регуляризации $\dot{\gamma}_{\min}$).
  * **`CarreauViscosityModel`** / **`HerschelBulkleyViscosityModel`** — модели для полимеров, расплавов и вязкопластичных сред.

---

## 6. Уровень 4: Контейнеры материалов (Фасады)

### Общие сущности и интерфейс
* **`sealed class ChemicalComposition`** — химический состав материала (для расчетов $M_s$, твердости, молярной массы смеси и т.д.).
  * `IReadOnlyDictionary<string, double> Elements { get; }` (Символ элемента/компонента $\to$ массовая доля).
  * `double GetFraction(string elementSymbol)` (возвращает `0.0`, если элемент отсутствует).

```csharp
public interface IMaterial
{
    string Id { get; }
    string Name { get; }
    ChemicalComposition? Composition { get; }
}
```

### Вспомогательные блоки паспорта
1. **`sealed class ThermalProperties<TState>`** (единый для Solid и Fluid)
   * `IProperty<TState> Density { get; }` ($\rho$)
   * `IProperty<TState> SpecificHeat { get; }` ($C_p$)
   * `IProperty<TState> ThermalConductivity { get; }` ($\lambda$)
2. **`sealed class SolidificationProperties`** (интервал кристаллизации для Solid)
   * `double SolidusTemperature { get; }` ($T_{\text{solidus}}$, К)
   * `double LiquidusTemperature { get; }` ($T_{\text{liquidus}}$, К)
   * `double ZeroStrengthTemperature { get; }` ($T_{\text{ZST}}$, температура когерентности; при $T \ge T_{\text{ZST}}$ решатель обнуляет напряжения и накопленную пластическую деформацию)
   * `double LatentHeatOfFusion { get; }` (удельная теплота плавления/кристаллизации, Дж/кг)
   * `IProperty<double>? SolidFractionCurve { get; }` (кривая доли твердой фазы $f_s(T)$ в двухфазной зоне)
3. **`sealed class MechanicalProperties`** (для Solid)
   * `IProperty<SolidState> YoungsModulus { get; }` ($E$)
   * `IProperty<SolidState> PoissonsRatio { get; }` ($\nu$)
   * `IProperty<SolidState> ThermalExpansion { get; }` ($\alpha_{\text{CTE}}$)
   * `IHardeningModel? Hardening { get; }` (`null` для чисто упругого материала)
4. **`sealed class MetallurgicalProperties`** (для Solid)
   * `IReadOnlyList<IPhaseTransformation> Transformations { get; }`
   * `IProperty<SolidState>? LatentHeat { get; }` (скрытая теплота твердотельных фазовых переходов)
   * `IGrainGrowthModel? GrainGrowth { get; }`
   * `IHardnessModel? Hardness { get; }`
5. **`sealed class HydrodynamicProperties`** (для Fluid)
   * `IViscosityModel Viscosity { get; }` ($\mu_{\text{eff}}$)
