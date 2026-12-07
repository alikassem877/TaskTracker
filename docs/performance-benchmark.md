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
| 1 | 0.966 ms | Sequential Scan | 100 | 9,900 |
| 2 | 0.597 ms | Sequential Scan | 100 | 9,900 |
| 3 | 0.604 ms | Sequential Scan | 100 | 9,900 |
| **Average** | **0.722 ms** | | | |

### After index

| Run | Execution time | Scan type | Rows returned |
|---|---:|---|---:|
| 1 | 0.068 ms | Bitmap Heap + Bitmap Index Scan | 100 |
| 2 | 0.047 ms | Bitmap Heap + Bitmap Index Scan | 100 |
| 3 | 0.051 ms | Bitmap Heap + Bitmap Index Scan | 100 |
| **Average** | **0.055 ms** | | |

### Execution plan comparison

The composite index changed PostgreSQL's execution plan from a Sequential Scan to a Bitmap Heap Scan using a Bitmap Index Scan on `IX_Tasks_UserId_IsDone`.

Both plans returned the same 100 matching rows. Before the index, PostgreSQL removed 9,900 rows through filtering. After the index, it used the composite index to identify matching rows.

The measured average execution times were 0.722 ms before the index and 0.055 ms after the index. These measurements are specific to this dataset and test environment.

## Raw execution plans

### Before index — Run 1

```text
Seq Scan on "Tasks"  (cost=0.00..189.00 rows=50 width=18) (actual time=0.010..0.954 rows=100.00 loops=1)
  Filter: ((NOT "IsDone") AND ("UserId" = 2))
  Rows Removed by Filter: 9900
  Buffers: shared hit=64
Planning Time: 0.039 ms
Execution Time: 0.966 ms
```

### Before index — Run 2

```text
Seq Scan on "Tasks"  (cost=0.00..189.00 rows=50 width=18) (actual time=0.010..0.590 rows=100.00 loops=1)
  Filter: ((NOT "IsDone") AND ("UserId" = 2))
  Rows Removed by Filter: 9900
  Buffers: shared hit=64
Planning Time: 0.040 ms
Execution Time: 0.597 ms
```

### Before index — Run 3

```text
Seq Scan on "Tasks"  (cost=0.00..189.00 rows=50 width=18) (actual time=0.006..0.597 rows=100.00 loops=1)
  Filter: ((NOT "IsDone") AND ("UserId" = 2))
  Rows Removed by Filter: 9900
  Buffers: shared hit=64
Planning Time: 0.027 ms
Execution Time: 0.604 ms
```

### After index — Run 1

```text
Bitmap Heap Scan on "Tasks"  (cost=4.80..68.42 rows=50 width=18) (actual time=0.035..0.060 rows=100.00 loops=1)
  Recheck Cond: (("UserId" = 2) AND (NOT "IsDone"))
  Heap Blocks: exact=64
  Buffers: shared hit=66
  ->  Bitmap Index Scan on "IX_Tasks_UserId_IsDone"  (cost=0.00..4.79 rows=50 width=0) (actual time=0.005..0.005 rows=100.00 loops=1)
        Index Cond: (("UserId" = 2) AND ("IsDone" = false))
        Index Searches: 1
        Buffers: shared hit=2
Planning Time: 0.034 ms
Execution Time: 0.068 ms
```

### After index — Run 2

```text
Bitmap Heap Scan on "Tasks"  (cost=4.80..68.42 rows=50 width=18) (actual time=0.016..0.039 rows=100.00 loops=1)
  Recheck Cond: (("UserId" = 2) AND (NOT "IsDone"))
  Heap Blocks: exact=64
  Buffers: shared hit=66
  ->  Bitmap Index Scan on "IX_Tasks_UserId_IsDone"  (cost=0.00..4.79 rows=50 width=0) (actual time=0.006..0.006 rows=100.00 loops=1)
        Index Cond: (("UserId" = 2) AND ("IsDone" = false))
        Index Searches: 1
        Buffers: shared hit=2
Planning Time: 0.033 ms
Execution Time: 0.047 ms
```

### After index — Run 3

```text
Bitmap Heap Scan on "Tasks"  (cost=4.80..68.42 rows=50 width=18) (actual time=0.017..0.042 rows=100.00 loops=1)
  Recheck Cond: (("UserId" = 2) AND (NOT "IsDone"))
  Heap Blocks: exact=64
  Buffers: shared hit=66
  ->  Bitmap Index Scan on "IX_Tasks_UserId_IsDone"  (cost=0.00..4.79 rows=50 width=0) (actual time=0.006..0.006 rows=100.00 loops=1)
        Index Cond: (("UserId" = 2) AND ("IsDone" = false))
        Index Searches: 1
        Buffers: shared hit=2
Planning Time: 0.037 ms
Execution Time: 0.051 ms
```

## Conclusion

The composite index on `(UserId, IsDone)` changed the query execution plan from a Sequential Scan to a Bitmap Index Scan followed by a Bitmap Heap Scan.

The query returned the same 100 matching rows in all runs. The execution-plan change demonstrates how a composite index can help PostgreSQL queries that frequently filter on the same combination of columns.

Results are specific to this dataset and test environment. Execution times can vary due to caching and database conditions.