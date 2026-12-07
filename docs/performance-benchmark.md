\# PostgreSQL Index Performance Benchmark



Date: 2026-12-07



\## Setup

\- Database: TaskTrackerBenchmarkDb

\- Dataset: 10,000 tasks

\- Index: IX\_Tasks\_UserId\_IsDone

\- Columns: UserId, IsDone



\## Query

```sql

EXPLAIN (ANALYZE, BUFFERS)

SELECT \*

FROM "Tasks"

WHERE "UserId" = 2 AND "IsDone" = false;

