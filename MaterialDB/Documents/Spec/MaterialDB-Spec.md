# Архитектурная спецификация базы материалов (C#)

## Текущий контракт фаз материала

В каталоге MaterialDB/Models находятся модель твёрдости Куркина HardnessModel и модель пластичности PlasticityModel. Класс PhaseReaction и его наследники расположены в каталоге MaterialDB/PhaseReactions. Модели плотности IdealGasDensity и TemperaturePressureDensity и модель вязкости SutherlandViscosity расположены в каталоге MaterialDB/MaterialProperties. Все перечисленные классы принадлежат пространству имён MaterialDB.Models. Модели используют расчётные свойства из пространства имён MaterialDB.MaterialProperties.

В проекте `MaterialCatalog` индексирует доменные объекты по ключам файла. Общий класс `Material` хранит сведения, общие для твёрдых тел и флюидов, а `Material<TState>` задаёт вычислительный контракт. `LegacyMaterialImporter` читает начальные объёмные доли из таблицы «Структура» старого `.jsf`. Историческое имя столбца «Масс.доли» используется для совместимости с форматом.

`MetalicMaterial` наследуется от `SolidMaterial` и содержит температуры солидуса и ликвидуса. Его конструктор требует, чтобы у каждой фазы был задан предел текучести, включая фазы с нулевой начальной долей. При наличии `TS`, `TL` или имён металлургических процессов в `.jsf` загрузчик создаёт адаптер на основе `MetalicMaterial` и применяет ту же проверку. `ILegacyPhaseReactionNames` передаёт имена из этого адаптера в PreProc. Таблицы кинетики остаются в исходном `.jsf` до миграции моделей. Модель Куркина `HardnessModel` используется как самостоятельный расчётный класс.

`HardnessModel` принимает химический состав и по умолчанию назначает первые пять индексов фаз. `Configure` принимает пять различных неотрицательных индексов. При вызове `Evaluate` все эти индексы должны присутствовать в фазовом состоянии. Доли назначенных фаз используются без перенормировки.

`Material<TState>` хранит упорядоченный список `IReadOnlyList<MaterialPhase<TState>> Phases`. Через базовый `Material` доступен тот же список как `IReadOnlyList<MaterialPhase>`. При создании материала список копируется и проверяется наличие фаз, уникальность их имён и сумма начальных долей с допуском `1e-6`.

Общий список `Material.PhaseTransitions` доступен для твёрдых материалов и флюидов. Конструктор материала проверяет индексы исходной и образующейся фаз по списку `Phases`. `PhaseReaction.EvaluateIncrement` возвращает приращение объёмной доли образующейся фазы за шаг, используя текущие объёмные доли. `KostinenReaction` и `AvramiReaction` реализуют модели Костеньяна и JMAK.

`MaterialDB.Models.MetallurgicalModel.Calc` принимает начальное фазовое состояние, температуры начала и конца интервала, его длительность, число шагов и реакции. Модель делит интервал на равные шаги, считая температуру линейной по времени. Для каждой реакции она выделяет часть шага в допустимом диапазоне и вычисляет приращение по температуре на конце этой части. Реакции обрабатываются в порядке входного списка и используют состав после предыдущего переноса. Каждое положительное приращение ограничивается доступной долей исходной фазы и свободной долей продукта. Из исходной фазы вычитается та же доля, которая прибавляется к продукту.

Расчёт возвращает независимое фазовое состояние с конечной температурой. При нулевой длительности или пустом списке реакций исходные доли копируются. Для старта Аврами с нулевой доли продукта начальное приращение берётся из первого табличного уровня и вычитается из исходной фазы. Скорость после старта рассчитывается по прежней формуле.

`FilatovGrainSizeModel` рассчитывает рост аустенитного зерна. Конструктор принимает энергию активации `Q` в Дж/моль, множитель `A`, временной показатель `n` и химический состав в массовых процентах. Порог `AustenitizationTemperature` вычисляется в °C по корреляции для Ac3. `Calc` принимает начальный размер зерна, температуры начала и конца интервала в °C, длительность в секундах и число подшагов. Размер на входе и выходе выражается в единице длины, принятой при подборе `A`.

Температура внутри интервала считается линейной по времени. Для каждого подшага учитывается участок при температуре не ниже Ac3. В середине этого участка модель вычисляет коэффициент `k = A·exp(−Q/(R·T))`, где `T` задана в кельвинах, и добавляет к `d^(1/n)` вклад `k^(1/n)·Δt` за активное время. Ниже Ac3 размер сохраняется. Клиент передаёт размер зерна отдельно для каждой точки и может использовать один экземпляр модели для всех точек материала.

`MaterialPhase` содержит имя и неизменяемую начальную объёмную долю `InitialFraction`. `MaterialPhase<TState>` задаёт плотность и удельную теплоёмкость фазы. `SolidMaterialPhase` добавляет ортотропную теплопроводность и `SolidMechanicalProperties`. В механических свойствах фазы находятся модуль Юнга, коэффициент Пуассона, ТКЛР и параметры пластичности. `FluidMaterialPhase` добавляет теплопроводность и динамическую вязкость. Кинематическая вязкость вычисляется для отдельной фазы.

Признак `MaterialPhase.IsCompressible` определяется при создании фазы по модели плотности. Он установлен для `IdealGasDensity` и `TemperaturePressureDensity`. `TemperaturePressureDensity` использует `Table2D` с температурой в строках и давлением в столбцах. В расчёте координаты берутся из `FluidMaterialState.Temperature` и `FluidMaterialState.Pressure`. Для импорта таблиц плотности типа `TemperaturePressure` используется та же модель.

Свойства фаз используют существующий `IMaterialProperty<TState>`. У твёрдых фаз используется `PhaseMaterialState`, у фаз флюида — `FluidMaterialState`. Свойства `YieldStrength`, `TensileStrength` и `HardeningCoefficient` в `SolidMechanicalProperties` имеют тип `IMaterialProperty<PhaseMaterialState>?`.

`SolidMaterialPhase.IsPlasticity` возвращает `None` при отсутствии предела текучести, `Ideal`, когда задан только предел текучести, и `Hardening`, когда заданы все три параметра. Параметры задаются через `SolidMechanicalProperties.SetPlasticity`. Установка `None` очищает все параметры пластичности, а установка `Ideal` сохраняет предел текучести. Клиент создаёт `PlasticityModel` из механических свойств фазы и выбирает `HardeningLaw` со значением `Linear` или `Exponential`. Модель проверяет наличие всех трёх свойств при выборе закона. При смене режима фазы клиент обновляет закон в своей модели.

`PhaseMaterialState` копирует начальные объёмные доли из списка фаз. `FluidMaterialState` наследует этот контракт. Текущие объёмные доли хранятся в каждой расчётной точке и обновляются после проверки числа компонент, диапазона значений и суммы. Порядок долей соответствует порядку `Material.Phases`. Конструкторы состояний от `PhaseDefinition` поддерживаются для существующих клиентов.

`MechanicalSolidMaterialState` хранит состояние точки в упругом и упругопластическом расчёте. В него входят тензоры напряжений, полной, упругой и тепловой деформации, тензор пластической коррекции приращения деформации и накопленная эквивалентная пластическая деформация. `EvaluateHardening` вычисляет добавку к пределу текучести по текущему состоянию точки и механическим свойствам фазы. Расчёт сообщает об ошибке, если задан полный набор для упрочнения без выбора закона или у выбранного закона отсутствуют параметры. При импорте `.jsf` код закона 1 соответствует линейному упрочнению, а код 2 — экспоненциальному. Клиент получает выбор из `ILegacyHardeningLaw.LegacyHardeningLaw` импортированного материала и применяет его к фазам в режиме `Hardening`.

Конструкторы расчётных материалов принимают описания фаз. `Material<TState>` реализует `GetDensity(in state)` и `GetSpecificHeat(in state)` для `SolidMaterial` и `FluidMaterial`. Метод `FluidMaterial.GetThermalConductivity` возвращает число, `SolidMaterial.GetThermalConductivity` возвращает новый массив из трёх компонент X, Y, Z. Молярная масса идеального газа передаётся модели `IdealGasDensity`.

При объёмных долях phi_i плотность вычисляется как rho = sum(phi_i * rho_i), удельная массовая теплоёмкость при фиксированном фазовом составе как cp = sum(phi_i * rho_i * cp_i) / rho. Теплопроводность вычисляется непосредственно как k = sum(phi_i * k_i). Для SolidMaterial каждая компонента X, Y, Z вычисляется по объёмным долям при совпадающих главных осях фаз. Получение теплопроводности при объёмных долях использует свойства теплопроводности фаз.

Арифметическое усреднение по объёму является выбранной моделью гомогенизации теплопроводности. Энергетический вклад фазовых превращений задаётся отдельно.

Методы проверяют соответствие числа фаз, диапазон и сумму долей. Плотности присутствующих фаз должны быть конечными и положительными, теплоёмкости и компоненты теплопроводности — конечными и неотрицательными. Фазы с нулевой долей пропускаются до вычисления свойств. Эффективные результаты должны быть конечными.

[Массовая теплоёмкость и объёмная теплопроводность смеси в COMSOL](https://doc.comsol.com/6.4/doc/com.comsol.help.cfd/cfd_ug_fluidflow_multi.09.176.html), [правила смешения свойств](https://doc.comsol.com/6.3/doc/com.comsol.help.comsol/comsol_ref_materials.25.31.html)

[Диаграмма фаз материала](../MaterialDB-SolidMaterial-2.mdpuml)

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
