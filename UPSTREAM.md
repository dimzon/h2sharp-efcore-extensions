# Происхождение форка

Этот репозиторий — форк **провайдерной части** линейки
[Zomp.EFCore.WindowFunctions](https://github.com/zompinc/efcore-extensions) и
**Zomp.EFCore.BinaryFunctions**: те же расширения Entity Framework Core, но для движка
**H2Sharp** (порт H2 2.5 на C#, `https://github.com/dimzon/h2sharp`).

## Что форкнуто, а что — нет

Ядро линейки Zomp провайдерно-независимо: перевод вызовов в SQL, выражения окон, разбор
кадров `ROWS`/`RANGE`. Оно **не форкуется** и берётся из nuget.org готовым пакетом:

| Пакет | Версия | Что в нём |
|---|---|---|
| `Zomp.EFCore.WindowFunctions` | `9.0.3-beta` | ядро оконных функций |
| `Zomp.EFCore.BinaryFunctions` | `9.0.3-beta` | ядро бинарных функций |

Форкуется только **адаптер** — слой, который подставляет в провайдер точки расширения EF
Core, специфичные для H2: генератор SQL, обработчик параметров, фильтр вычисляемых
выражений, посетитель перевода запросов и отображение типов.

| Пакет этого репозитория | Аналог в upstream |
|---|---|
| `H2Sharp.EntityFrameworkCore.WindowFunctions` | `Zomp.EFCore.WindowFunctions.Npgsql` |
| `H2Sharp.EntityFrameworkCore.BinaryFunctions` | `Zomp.EFCore.BinaryFunctions.Npgsql` |

## Точка отсчёта

| | |
|---|---|
| Upstream | https://github.com/zompinc/efcore-extensions |
| Коммит | `5d8e324bef77d3c28ce198290342c67cd229bdcc` |
| Что взято | опубликованные пакеты `9.0.3-beta` (nuspec указывает этот же коммит) и адаптеры `*.Npgsql` из него |
| Entity Framework Core | 9.0.x (`[9.0.14,10.0.0)`) |
| Target framework | `net8.0` |
| Дата клона | 2026-10-27 |

Ветка разработки — `main`.

## Что было изменено при клонировании

Адаптер `Zomp.EFCore.WindowFunctions.Npgsql` переписан под H2:

* `Npgsql` → `H2` в именах типов, сборок и пространств имён
  (`Zomp.EFCore.WindowFunctions.Npgsql` → `H2Sharp.EntityFrameworkCore.WindowFunctions`);
* базовые классы провайдера заменены на классы **H2Sharp**
  (`H2QuerySqlGenerator`, `H2ParameterBasedSqlProcessor`, `H2SqlNullabilityProcessor`,
  `H2EvaluatableExpressionFilter`, `H2QueryableMethodTranslatingExpressionVisitor`,
  `H2TypeMappingSource`);
* точка входа — `H2DbContextOptionsBuilder.UseWindowFunctions()`;
* SQL, который пишет адаптер, — SQL H2 2.5: `OVER(PARTITION BY … ORDER BY …)`,
  `RESPECT NULLS`/`IGNORE NULLS` — всё это эталонная H2 2.5 принимает.

Всё, что не переименовано, осталось именами upstream: `WindowFunctionsTranslator`,
`WindowFunctionExpression`, `WindowFunctionsSqlNullabilityProcessorHelper` и прочие — они
приходят из пакета `Zomp.EFCore.WindowFunctions`, и их имена менять нельзя: типы живут в
другой сборке.

Переводчик оконных функций у провайдера H2 **отсутствует** — как и у провайдера Npgsql:
разбор вызовов и построение выражения окна делает ядро, а H2 отвечает теми же типами,
что и PostgreSQL, кроме `AVG` (см. `README.md`).

## Лицензия

Upstream распространяется по [MIT](LICENSE). Этот форк остаётся под той же лицензией.
