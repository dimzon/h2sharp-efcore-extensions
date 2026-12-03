# H2Sharp.EntityFrameworkCore.Extensions

Расширения Entity Framework Core для **H2Sharp** — порта H2 Database 2.5 на C#
(<https://github.com/dimzon/h2sharp>): оконные функции и бинарные функции линейки
**Zomp.EFCore.WindowFunctions** / **Zomp.EFCore.BinaryFunctions**, перенесённые на H2.

Провайдер H2Sharp — <https://github.com/dimzon/h2sharp-efcore>.

> **Статус: alpha, наборы зелёные.** Проходят **96** тестов, **1** пропущен из-за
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
взят форк и что в нём переименовано — в [UPSTREAM.md](UPSTREAM.md).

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

Адаптер покрывает все оконные функции, которые предоставляет upstream
`Zomp.EFCore.WindowFunctions 9.0.3`:

| Группа | Функции |
|---|---|
| Нумерация и ранги | `ROW_NUMBER`, `RANK`, `DENSE_RANK`, `PERCENT_RANK` |
| Агрегаты | `COUNT`, `SUM`, `AVG`, `MIN`, `MAX` |
| Соседние строки | `LAG`, `LEAD` — с шагом, значением по умолчанию и `RESPECT`/`IGNORE NULLS` |
| Окно | `PARTITION BY` + `THEN BY`, `ORDER BY` + `THEN BY`, `ROWS` и `RANGE`, границы `UNBOUNDED`/`CURRENT ROW`/`PRECEDING`/`FOLLOWING` |
| H2-specific | `CUME_DIST`, `NTILE`, `FIRST_VALUE`, `LAST_VALUE`, `NTH_VALUE`, `RATIO_TO_REPORT`, `LISTAGG`, `ARRAY_AGG`, `MEDIAN`, `JSON_ARRAYAGG` |

Первые четыре группы — API upstream-ядра. Последняя строка — методы
`H2WindowFunctionsExtensions` в этом пакете: их переводит adapter-транслятор в тот же
`WindowFunctionExpression`, поэтому SQL генерирует upstream, а H2 2.5 его принимает.

Типы H2-функций: `CUME_DIST`, `RATIO_TO_REPORT`, `MEDIAN` → `double`; `NTILE` → `long`;
`FIRST_VALUE`, `LAST_VALUE`, `NTH_VALUE` → тип значения `T`; `LISTAGG` → `string`;
`ARRAY_AGG` → `T[]`; `JSON_ARRAYAGG` → `JsonDocument`.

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

`JSON_OBJECTAGG` и фреймы `GROUPS`/`EXCLUDE` пока не обёрнуты: у `JSON_OBJECTAGG` аргументы
пишутся как `KEY … VALUE …`, а upstream `WindowFunctionExpression` умеет только список через
запятую; для `GROUPS`/`EXCLUDE` в upstream нет типов фреймов. Это отдельная работа, а не
недостающая функция H2.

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

## Тесты

```bash
dotnet build H2Sharp.EntityFrameworkCore.Extensions.sln -c Release
dotnet test H2Sharp.EntityFrameworkCore.Extensions.sln -c Release --no-build
```

По умолчанию берётся выпущенный пакет `H2Sharp`; `-p:H2SharpProject=../h2sharp/src/H2Sharp/H2Sharp.csproj`
переключает сборку на локальный checkout движка.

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
[docs/DIVERGENCES.md](docs/DIVERGENCES.md).
