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

### Performance comparison

- Average before index: 0.722 ms
- Average after index: 0.055 ms
- Execution-time reduction: approximately 92.3%
- Speed improvement: approximately 13.1x

The composite index changed the execution plan from a sequential scan to a bitmap index scan followed by a bitmap heap scan. All runs returned the same 100 matching rows.

Results are specific to this dataset and test environment. Execution times can vary due to caching and database conditions.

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

The composite index on `(UserId, IsDone)` improved this query's measured average execution time from 0.722 ms to 0.055 ms, a reduction of approximately 92.3%.

PostgreSQL changed from scanning all 10,000 rows to using the composite index to identify the matching rows. This benchmark demonstrates the benefit of indexing columns commonly used together in filtering.
