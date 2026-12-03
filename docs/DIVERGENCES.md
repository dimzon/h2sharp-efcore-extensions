# DIVERGENCES — что адаптер делает правильно, а движок ещё не умеет

Проверено прогоном против пиннованного эталона (`h2-2.5.259-SNAPSHOT.jar`). Слева — что
адаптер генерирует, справа — что с этим делает эталонная H2 2.5 и что пока делает порт.

Правило реестра: **адаптер не подстраивается под текущие пробелы движка.** Он генерирует
то, что требует H2 2.5, и записывает расхождение здесь. Обход был бы временным решением,
закрепляющим временное ограничение в наблюдаемом поведении.

**Не работает — значит дефект порта.** Тест, падающий из-за неперенесённой в порт функции,
помечен трейтом `BlockedByPort` и остаётся в наборе: он делает видимым, что порт до сих пор
не догнал H2. Поэтому набор раздваивается на два прогона:

* `dotnet test --filter "Category!=BlockedByPort"` — зелёный: адаптер корректен настолько,
  насколько позволяет порт;
* `dotnet test --filter "Category=BlockedByPort"` — перечень дефектов порта, на которые
  адаптер подписан.

## Реестр пересмотра: что трогать, когда порт закрывает issue

Открытых дефектов порта, на которые подписан адаптер, нет. Issue dimzon/h2sharp#70
(`VARBINARY` → `SMALLINT`) закрыт: порт читает двухбайтовое значение так же, как эталон,
а тесты `ForumBinaryFunctionsTests.The_bytes_of_a_number_are_read_as_a_narrower_number` и
`ForumBinaryFunctionsTests.The_bytes_of_a_number_that_does_not_fit_are_read_as_a_narrower_number`
сняты с трейта `BlockedByPort` и проходят.

## Чтение числа из байтов: правило H2 2.5

H2 2.5 читает `VARBINARY` как число только когда длина двоичного значения **ровно** равна
ширине целевого типа; байты читаются в большом порядке, как знаковое число. Порт знает это
правило для `TINYINT`, `SMALLINT`, `INTEGER` и `BIGINT`.

| Приведение | Длина | H2 2.5 | Порт |
|---|---|---|---|
| `X'01'` → `TINYINT` | 1 | 1 | 1 |
| `X'0102'` → `SMALLINT` | 2 | 258 | 258 |
| `X'01020304'` → `INTEGER` | 4 | 16909060 | 16909060 |
| `X'0102030405060708'` → `BIGINT` | 8 | 72623859790382856 | 72623859790382856 |

Адаптер не обходит это правило: узкое число он читает из **последних** байтов большого
порядка — это и есть «наименее значимые байты», которых требует контракт
`DbFunctions.BinaryCast<TFrom, TTo>` upstream.

## Не расхождение, а возможности H2 2.5

Отдельно стоит отметить то, что расхождением порта не является: **H2 2.5 умеет приводить к
`VARBINARY` не всё**. Приведения `DOUBLE PRECISION`, `REAL`, `NUMERIC`, `BOOLEAN`, `TIMESTAMP`,
`DATE` и `TIME` к `VARBINARY` в эталоне нет, и порт ведёт себя так же: `CAST(x AS varbinary)`
отвечает ошибкой преобразования.

| Вызов | Ответ H2 2.5 |
|---|---|
| `GetBytes(int)` | 4 байта, большой порядок |
| `GetBytes(short)` | 2 байта |
| `GetBytes(byte)` | 1 байт |
| `GetBytes(long)` | 8 байт |
| `GetBytes(Guid)` | 16 байт, как в UUID |
| `GetBytes(string)` | UTF-8 |
| `GetBytes(bool)` | нет приведения: байт `01` или `00` пишет адаптер через `CASE` |
| `GetBytes(double)`, `GetBytes(decimal)`, `GetBytes(DateTime)` | приведения в H2 2.5 нет |

## Не расхождение, а типы H2

Отдельно стоит отметить то, что расхождением порта не является: **H2 отвечает оконными
функциями своими типами**, а не теми, что записаны в не-generic перегрузках `EF.Functions`:

| Вызов | Тип в H2 2.5 | Что писать в generic-перегрузке |
|---|---|---|
| `COUNT` | `BIGINT` | `Count<long>` |
| `SUM` над `int` | `BIGINT` | `Sum<int, long>` |
| `AVG` над `int` | `DOUBLE PRECISION` | `Avg<int, double>` |
| `AVG` над `double`, `BIGINT`, `NUMERIC` | `DECFLOAT` | `Avg<double, decimal>` |
| `MIN`, `MAX` над `int` | `INTEGER` | `Max<int, int>` |
| `ROW_NUMBER`, `RANK`, `DENSE_RANK` | `BIGINT` | `RowNumber`, `Rank`, `DenseRank` |
| `PERCENT_RANK` | `DOUBLE PRECISION` | `PercentRank` |

Не-generic перегрузки (`EF.Functions.Count(over)`, `EF.Functions.Sum(x, over)`,
`EF.Functions.Avg(x, over)`) на H2 читать нельзя: они ждут `int`, а H2 отвечает `BIGINT`
или `DOUBLE PRECISION`, и чтение падает с `InvalidCastException`. Так же ведёт себя и
PostgreSQL, и upstream для PostgreSQL требует generic-перегрузок (`Count<long>`,
`Sum<long>`, `Avg<decimal>`). Это контракт API, а не дефект порта: приводить H2 к
`int` пришлось бы приписывать в SQL приведение, которого нет ни в H2 2.5, ни в
PostgreSQL.

## Ограничение upstream: оконная функция внутри `ThenBy`

Отдельно стоит отметить то, что расхождением порта не является: **rewrite оконной функции
внутри `ThenBy` не реализован в upstream** (`Zomp.EFCore.WindowFunctions`), который
потребляется из NuGet. Тест `ForumSubQueryTests.A_nested_window_function_in_the_second_order`
пропущен по той же причине, по которой его пропускает upstream: `WindowFunctionInsideWhereDetector`
падает с `ArgumentException`, когда в `ThenBy` стоит вложенная оконная функция. Простой
`ThenBy` с оконной функцией работает: `ForumSubQueryTests.A_window_function_in_the_second_order`.

## H2-функции поверх upstream API

В API `Zomp.EFCore.WindowFunctions 9.0.3` нет `CUME_DIST`, `NTILE`, `FIRST_VALUE`,
`LAST_VALUE`, `NTH_VALUE`, `RATIO_TO_REPORT`, `LISTAGG`, `ARRAY_AGG`, `MEDIAN`,
`JSON_ARRAYAGG` и `JSON_OBJECTAGG`, хотя H2 2.5 их умеет. Это не дефект порта: это граница
upstream-ядра. Адаптер закрывает её методами `H2WindowFunctionsExtensions` и translator-ом,
который строит тот же `WindowFunctionExpression`, что и upstream. SQL генерирует upstream,
а эталон H2 2.5 его принимает. Тесты — `ForumH2WindowFunctionsTests`.

Фреймы — вторая граница upstream-ядра: его `WindowFunctionExpression` знает только `ROWS`
и `RANGE` без `EXCLUDE`. H2 2.5 умеет `GROUPS` и `EXCLUDE` на всех трёх единицах, поэтому
адаптер строит собственный `H2WindowFrameRowOrRange` (наследник публичного
`RowOrRangeExpression`) и печатает фрейм сам; окно, аргументы и типы по-прежнему задаёт
upstream-выражение. API — `H2WindowFrameExtensions`: `Groups()`, границы `GroupsFrom...`/
`GroupsTo...` и исключения `GroupsExclude...`, а для готового `ROWS`/`RANGE`-фрейма —
`ExcludeCurrentRow`, `ExcludeGroup`, `ExcludeTies`, `ExcludeNoOthers`. Тесты —
`ForumFrameTests`.

## Измерение

Зелёный прогон (`Category!=BlockedByPort`) — то, что адаптер уже умеет; отдельный прогон
`Category=BlockedByPort` пуст: открытых дефектов порта нет.

| Набор | Прошло | Пропущено | Всего | Дефектов порта |
|---|---:|---:|---:|---:|
| `H2Sharp.EntityFrameworkCore.WindowFunctions.Tests` | 91 | 1 | 92 | 0 |
| `H2Sharp.EntityFrameworkCore.BinaryFunctions.Tests` | 11 | 0 | 11 | 0 |
| **Итого** | **102** | **1** | **103** | **0** |

Пропуск — ограничение upstream `Zomp.EFCore.WindowFunctions`: оконная функция внутри
`ThenBy` не переписывается. Это не дефект порта и не дефект адаптера.
