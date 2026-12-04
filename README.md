<p align="center">
  <img src="assets/h2sharp-icon-512.png" alt="H2Sharp" width="120">
</p>

# H2Sharp.EntityFrameworkCore.Extensions

Расширения Entity Framework Core для **H2Sharp** — порта H2 Database 2.5 на C#
(<https://github.com/dimzon/h2sharp>): оконные функции и бинарные функции линейки
**Zomp.EFCore.WindowFunctions** / **Zomp.EFCore.BinaryFunctions**, перенесённые на H2.

Провайдер H2Sharp — <https://github.com/dimzon/h2sharp-efcore>.

## Документация и проекты

| | |
|---|---|
| **Документация** | [dimzon.github.io/h2sharp-site](https://dimzon.github.io/h2sharp-site/) — SQL-справочник, .NET API и статус |
| **Движок** | [H2Sharp](https://github.com/dimzon/h2sharp) — [`H2Sharp`](https://www.nuget.org/packages/H2Sharp) |
| **EF Core провайдер** | [H2Sharp.EntityFrameworkCore](https://github.com/dimzon/h2sharp-efcore) — [`H2Sharp.EntityFrameworkCore`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore) |
| **linq2db провайдер** | [H2Sharp.Linq2Db](https://github.com/dimzon/h2sharp-linq2db) — [`H2Sharp.Linq2Db`](https://www.nuget.org/packages/H2Sharp.Linq2Db) |

> **Статус: alpha, наборы зелёные.** Проходят **102** теста, **1** пропущен из-за
> ограничения upstream, тестов с `BlockedByPort` нет: всё, что спрашивают наборы, порт
> читает.

## Что в репозитории

| Проект | Что это |
|---|---|
| `src/H2Sharp.EntityFrameworkCore.WindowFunctions` | адаптер оконных функций под H2 |
| `src/H2Sharp.EntityFrameworkCore.BinaryFunctions` | адаптер бинарных функций под H2 |
| `test/H2Sharp.EntityFrameworkCore.Extensions.Testing` | общие помощники набора: модель форума, наполнение, эталон H2 2.5 |
| `test/H2Sharp.EntityFrameworkCore.WindowFunctions.Tests` | тесты оконных функций |
| `test/H2Sharp.EntityFrameworkCore.BinaryFunctions.Tests` | тесты бинарных функций |

Провайдерно-независимое ядро не форкуется: `Zomp.EFCore.WindowFunctions` и
`Zomp.EFCore.BinaryFunctions` берутся из nuget.org. Форкуется только адаптер — слой,
который подставляет в провайдер точки расширения EF Core, специфичные для H2. Откуда
взят форк и что в нём переименовано — в
[UPSTREAM.md](https://github.com/dimzon/h2sharp-efcore-extensions/blob/main/UPSTREAM.md).

## Пакеты

| Пакет | Что внутри |
|---|---|
| [`H2Sharp.EntityFrameworkCore.WindowFunctions`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.WindowFunctions) | оконные функции |
| [`H2Sharp.EntityFrameworkCore.BinaryFunctions`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.BinaryFunctions) | бинарные функции |

Оба пакета — prerelease `9.0.0-alpha.4`: движок H2Sharp ещё `0.x`.

```bash
dotnet add package H2Sharp.EntityFrameworkCore.WindowFunctions --version 9.0.0-alpha.4
dotnet add package H2Sharp.EntityFrameworkCore.BinaryFunctions --version 9.0.0-alpha.4
```

## Как пользоваться

```csharp
options.UseH2("Data Source=…");

// оконные функции
options.UseWindowFunctions();

// бинарные функции
options.UseBinaryFunctions();
```

Оба вызова добавляют в провайдер свои точки расширения; они не мешают друг другу и могут
быть вызваны вместе.

## Какие оконные функции поддержаны

Адаптер покрывает всё, что предоставляет upstream `Zomp.EFCore.WindowFunctions 9.0.3-beta`,
и добавляет функции, которые умеет H2 2.5, но upstream не оборачивает:

| Группа | Функции |
|---|---|
| Нумерация и ранги | `ROW_NUMBER`, `RANK`, `DENSE_RANK`, `PERCENT_RANK` |
| Агрегаты | `COUNT`, `SUM`, `AVG`, `MIN`, `MAX` |
| Соседние строки | `LAG`, `LEAD` — с шагом, значением по умолчанию и `RESPECT`/`IGNORE NULLS` |
| Окно | `PARTITION BY` + `THEN BY`, `ORDER BY` + `THEN BY`, `ROWS`, `RANGE` и `GROUPS`, границы `UNBOUNDED`/`CURRENT ROW`/`PRECEDING`/`FOLLOWING`, `EXCLUDE` |
| H2-specific | `CUME_DIST`, `NTILE`, `FIRST_VALUE`, `LAST_VALUE`, `NTH_VALUE`, `RATIO_TO_REPORT`, `LISTAGG`, `ARRAY_AGG`, `MEDIAN`, `JSON_ARRAYAGG`, `JSON_OBJECTAGG` |

Первые три группы и `ROWS`/`RANGE` в четвёртой — API upstream-ядра; `GROUPS`/`EXCLUDE` в
четвёртой и последняя строка — методы этого пакета. Adapter-транслятор строит тот же
`WindowFunctionExpression`, поэтому окно и типы задаёт upstream, а H2-специфичный фрейм
печатает генератор адаптера; H2 2.5 этот SQL принимает.

Типы H2-функций: `CUME_DIST`, `RATIO_TO_REPORT`, `MEDIAN` → `double`; `NTILE` → `long`;
`FIRST_VALUE`, `LAST_VALUE`, `NTH_VALUE` → тип значения `T`; `LISTAGG` → `string`;
`ARRAY_AGG` → `T[]`; `JSON_ARRAYAGG` и `JSON_OBJECTAGG` → `JsonDocument`.

```csharp
using H2Sharp.EntityFrameworkCore.WindowFunctions;

var ranked = context.Posts
    .OrderBy(p => p.Id)
    .Select(p => new
    {
        CumeDist = EF.Functions.CumeDist(EF.Functions.Over().OrderBy(p.Id)),
        Bucket = EF.Functions.Ntile(4, EF.Functions.Over().OrderBy(p.Id)),
        First = EF.Functions.FirstValue(p.Id, EF.Functions.Over().OrderBy(p.Id)
            .Rows().FromUnbounded().ToUnbounded()),
    })
    .ToList();
```

### Фреймы `GROUPS` и `EXCLUDE`

Upstream-ядро знает `ROWS` и `RANGE` без `EXCLUDE`. H2 2.5 умеет третью единицу фрейма —
`GROUPS` — и исключение `EXCLUDE { CURRENT ROW | GROUP | TIES | NO OTHERS }` на любой из
трёх единиц. Адаптер добавляет их методами `H2WindowFrameExtensions`:

```csharp
var counts = context.Posts
    .OrderBy(p => p.Id)
    .Select(p => EF.Functions.Count<long>(
        EF.Functions.Over()
            .OrderBy(p.AuthorId)
            .Groups()                    // единица фрейма
            .GroupsFromPreceding(1)      // начало
            .GroupsToCurrentRow()        // конец
            .GroupsExcludeTies()));       // исключение из фрейма
```

Методы границ `GROUPS` названы с префиксом `Groups`, потому что имена `FromUnbounded`,
`ToCurrentRow` и т. п. уже заняты upstream-методами для `ROWS`/`RANGE` и затеняли бы их.
`EXCLUDE` на готовом `ROWS`/`RANGE`-фрейме включается методами `ExcludeCurrentRow()`,
`ExcludeGroup()`, `ExcludeTies()` и `ExcludeNoOthers()`.

## Типы результата оконных функций на H2

Оконные функции отвечают теми типами, какие им даёт H2 2.5, а не те, что записаны в
не-generic перегрузках `EF.Functions`. Поэтому вызывать их нужно через generic-перегрузку
и указывать `TResult` — тип, который вернёт H2:

| Вызов | Тип в H2 2.5 | `TResult` |
|---|---|---|
| `COUNT` | `BIGINT` | `long` |
| `SUM` над `int` | `BIGINT` | `long` |
| `AVG` над `int` | `DOUBLE PRECISION` | `double` |
| `AVG` над `double`, `BIGINT`, `NUMERIC` | `DECFLOAT` | `decimal` |
| `MIN`, `MAX` над `int` | `INTEGER` | `int` |
| `ROW_NUMBER`, `RANK`, `DENSE_RANK` | `BIGINT` | `long` |
| `PERCENT_RANK` | `DOUBLE PRECISION` | `double` |

```csharp
// правильно
var count = context.Posts.Select(p => EF.Functions.Count<long>(EF.Functions.Over()));

// неправильно: H2 отвечает BIGINT, а перегрузка ждёт int
var count = context.Posts.Select(p => EF.Functions.Count(EF.Functions.Over()));
```

Так же ведёт себя и PostgreSQL: generic-перегрузка с `TResult` — это контракт провайдера,
а не обход. В upstream для PostgreSQL это `Count<long>`, `Sum<long>`, `Avg<decimal>`; для
H2 `AVG` отвечает `DOUBLE PRECISION`, поэтому `Avg<int, double>`. Среднее
`double` H2 отвечает `DECFLOAT` — типом, который держит десятичную дробь точно, — поэтому
`Avg<double, decimal>`.

## Какие бинарные функции поддержаны

Адаптер даёт H2-реализацию функций upstream `Zomp.EFCore.BinaryFunctions 9.0.3-beta`:

| Функция | Что делает | Результат |
|---|---|---|
| `GetBytes(value)` | байты значения, старший байт первым | `byte[]`, `byte[]?` для nullable-входа |
| `Concat(left, right)` | склеивает байты | `byte[]?` |
| `Substring(bytes, start, length)` | срез байтов; `start` считается с 1, как в H2 | `byte[]?` |
| `ToValue<T>(bytes)` | число из байтов | `T?` |
| `BinaryCast<TFrom, TTo>(value)` | читает младшие байты как более узкое или широкое число | `TTo`, `TTo?` для nullable-входа |

`GetBytes` поддерживает `TINYINT`, `SMALLINT`, `INTEGER`, `BIGINT`, `BOOLEAN`, `UUID`,
`VARCHAR` (UTF-8) и `VARBINARY`. Для `BOOLEAN` приведения к `VARBINARY` в H2 2.5 нет, поэтому
байт `01`/`00` пишет сам адаптер через `CASE`. У `DOUBLE PRECISION`, `REAL`, `NUMERIC`,
`DATE`, `TIME` и `TIMESTAMP` приведения к `VARBINARY` в H2 2.5 тоже нет — `GetBytes` для них
отвечает ошибкой преобразования, как и эталон.

Байты H2 — big-endian: число из четырёх байт пишется от старшего к младшему. `ToValue<T>`
читает число, только когда двоичное значение ровно ширины целевого типа; `BinaryCast` берёт
из него младшие байты.

```csharp
using H2Sharp.EntityFrameworkCore.BinaryFunctions;

var rows = context.Users
    .OrderBy(u => u.Id)
    .Select(u => new
    {
        Bytes = EF.Functions.GetBytes(u.Id),
        Id = EF.Functions.ToValue<int>(EF.Functions.GetBytes(u.Id)),
        Narrow = EF.Functions.BinaryCast<int, short>(u.Id + 65536),
    })
    .ToList();
```

## Тесты

```bash
dotnet build H2Sharp.EntityFrameworkCore.Extensions.sln -c Release
dotnet test H2Sharp.EntityFrameworkCore.Extensions.sln -c Release --no-build
```

По умолчанию провайдер берётся из соседнего checkout `../h2sharp-efcore`, а движок — из
выпущенного пакета `H2Sharp`. `-p:UseH2SharpProviderPackage=true` берёт из nuget.org и
провайдер — так собирается опубликованный пакет; `-p:H2SharpProject=../h2sharp/src/H2Sharp/H2Sharp.csproj`
переключает движок на локальный checkout.

Прогон раздваивается, как и в провайдере:

* `dotnet test --filter "Category!=BlockedByPort"` — зелёный: адаптер корректен настолько,
  насколько позволяет порт;
* `dotnet test --filter "Category=BlockedByPort"` — перечень дефектов движка; сейчас он пуст.

Проверка ответов идёт **эталоном**: тот же SQL, что уходит в порт, отдаётся настоящей
H2 2.5 на JVM (`h2-2.5.259-SNAPSHOT.jar`) — см. `H2ReferenceOracle`. Тест против порта
доказывает лишь, что порт согласован сам с собой; эталон доказывает, что SQL — это SQL
H2 2.5. Путь к jar'у берётся из `H2SHARP_REFERENCE_H2_JAR`, а если его нет — тест
пропускается, а не падает: отсутствие эталона не является дефектом адаптера.

Расхождения между тем, что пишет адаптер, и тем, что умеет порт, перечислены в
[docs/DIVERGENCES.md](https://github.com/dimzon/h2sharp-efcore-extensions/blob/main/docs/DIVERGENCES.md).
