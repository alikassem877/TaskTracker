# PostgreSQL Index Performance Benchmark



**Date:** 2026-12-07



## Setup



- Database: `TaskTrackerBenchmarkDb`

- Dataset: 10,000 tasks

- Tested user: `UserId = 2`

- Index: `IX_Tasks_UserId_IsDone`

- Indexed columns: `UserId`, `IsDone`



## Query



```sql

EXPLAIN (ANALYZE, BUFFERS)

SELECT *

FROM "Tasks"

WHERE "UserId" = 2 AND "IsDone" = false;

```



## Results



### Before index



| Run | Execution time | Scan type | Rows returned | Rows removed |

|---|---:|---|---:|---:|

| 1 | 0.560 ms | Sequential Scan | 100 | 9,900 |

| 2 | 0.695 ms | Sequential Scan | 100 | 9,900 |

| 3 | 1.927 ms | Sequential Scan | 100 | 9,900 |

| **Average** | **1.061 ms** | | | |



### After index



| Run | Execution time | Scan type | Rows returned |

|---|---:|---|---:|

| 1 | 0.222 ms | Bitmap Heap + Bitmap Index Scan | 100 |

| 2 | 0.093 ms | Bitmap Heap + Bitmap Index Scan | 100 |

| 3 | 0.093 ms | Bitmap Heap + Bitmap Index Scan | 100 |

| **Average** | **0.136 ms** | | |



### Performance comparison



- Average before index: 1.061 ms

- Average after index: 0.136 ms

- Execution-time reduction: approximately 87.2%

- Speed improvement: approximately 7.8x



The composite index changed the execution plan from a sequential scan to a bitmap index scan followed by a bitmap heap scan. All runs returned the same 100 matching rows.



Results are specific to this dataset and test environment. Execution times can vary due to caching and database conditions.



## Raw execution plans



### Before index — Run 1



```text

Seq Scan on "Tasks"  (cost=0.00..189.00 rows=50 width=18) (actual time=0.006..0.552 rows=100.00 loops=1)

&#x20; Filter: ((NOT "IsDone") AND ("UserId" = 2))

&#x20; Rows Removed by Filter: 9900

&#x20; Buffers: shared hit=64

Planning Time: 0.024 ms

Execution Time: 0.560 ms

```



### Before index — Run 2



```text

Seq Scan on "Tasks"  (cost=0.00..189.00 rows=50 width=18) (actual time=0.021..0.671 rows=100.00 loops=1)

&#x20; Filter: ((NOT "IsDone") AND ("UserId" = 2))

&#x20; Rows Removed by Filter: 9900

&#x20; Buffers: shared hit=64

Planning:

&#x20; Buffers: shared hit=6 dirtied=2

Planning Time: 0.985 ms

Execution Time: 0.695 ms

```



### Before index — Run 3



```text

Seq Scan on "Tasks"  (cost=0.00..189.00 rows=50 width=18) (actual time=0.020..1.903 rows=100.00 loops=1)

&#x20; Filter: ((NOT "IsDone") AND ("UserId" = 2))

&#x20; Rows Removed by Filter: 9900

&#x20; Buffers: shared hit=64

Planning Time: 0.094 ms

Execution Time: 1.927 ms

```



### After index — Run 1



```text

Bitmap Heap Scan on "Tasks"  (cost=4.80..68.42 rows=50 width=18) (actual time=0.105..0.200 rows=100.00 loops=1)

&#x20; Recheck Cond: (("UserId" = 2) AND (NOT "IsDone"))

&#x20; Heap Blocks: exact=64

&#x20; Buffers: shared hit=64 read=2

&#x20; ->  Bitmap Index Scan on "IX_Tasks_UserId_IsDone"  (cost=0.00..4.79 rows=50 width=0) (actual time=0.055..0.055 rows=100.00 loops=1)

&#x20;       Index Cond: (("UserId" = 2) AND ("IsDone" = false))

&#x20;       Index Searches: 1

&#x20;       Buffers: shared read=2

Planning:

&#x20; Buffers: shared hit=15 read=1

Planning Time: 0.181 ms

Execution Time: 0.222 ms

```



### After index — Run 2



```text

Bitmap Heap Scan on "Tasks"  (cost=4.80..68.42 rows=50 width=18) (actual time=0.027..0.078 rows=100.00 loops=1)

&#x20; Recheck Cond: (("UserId" = 2) AND (NOT "IsDone"))

&#x20; Heap Blocks: exact=64

&#x20; Buffers: shared hit=66

&#x20; ->  Bitmap Index Scan on "IX_Tasks_UserId_IsDone"  (cost=0.00..4.79 rows=50 width=0) (actual time=0.009..0.009 rows=100.00 loops=1)

&#x20;       Index Cond: (("UserId" = 2) AND ("IsDone" = false))

&#x20;       Index Searches: 1

&#x20;       Buffers: shared hit=2

Planning:

&#x20; Buffers: shared hit=34

Planning Time: 1.861 ms

Execution Time: 0.093 ms

```



### After index — Run 3



```text

Bitmap Heap Scan on "Tasks"  (cost=4.80..68.42 rows=50 width=18) (actual time=0.035..0.077 rows=100.00 loops=1)

&#x20; Recheck Cond: (("UserId" = 2) AND (NOT "IsDone"))

&#x20; Heap Blocks: exact=64

&#x20; Buffers: shared hit=66

&#x20; ->  Bitmap Index Scan on "IX_Tasks_UserId_IsDone"  (cost=0.00..4.79 rows=50 width=0) (actual time=0.014..0.014 rows=100.00 loops=1)

&#x20;       Index Cond: (("UserId" = 2) AND ("IsDone" = false))

&#x20;       Index Searches: 1

&#x20;       Buffers: shared hit=2

Planning Time: 0.078 ms

Execution Time: 0.093 ms

```



## Conclusion



The composite index on `(UserId, IsDone)` improved this query's measured average execution time from 1.061 ms to 0.136 ms. PostgreSQL used the index to locate matching rows instead of scanning the entire table. The benchmark demonstrates the benefit of indexing columns commonly used together in filtering.


