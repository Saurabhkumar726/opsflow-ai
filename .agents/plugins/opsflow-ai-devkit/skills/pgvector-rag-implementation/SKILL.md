---
name: pgvector-rag-implementation
description: Use this skill when implementing document chunking, embeddings, pgvector schema/HNSW indexes, hybrid vector+keyword search, or RAG context assembly.
---

# pgvector & RAG Implementation

## Architecture
1. **Ingestion & Chunking**: Split documents into semantic chunks with overlap, preserving source metadata (`document_id`, `chunk_index`, `tenant_id`, `source_uri`). Offload batch embedding to Hangfire background jobs.
2. **Schema & Indexing**:
   - Store embeddings in a `vector(N)` column matching the chosen embedding model dimensions.
   - Create an **HNSW** index (e.g., `vector_cosine_ops`) for low-latency approximate nearest neighbor search.
   - Filter by `tenant_id` / permissions **before or alongside** similarity ranking so unauthorized chunks are never retrieved.
3. **Hybrid Search**: Combine `pgvector` cosine similarity (`<=>`) with PostgreSQL full-text search (`ts_rank_cd`) using Reciprocal Rank Fusion (RRF) for exact keyword + semantic recall.
4. **Citation & Grounding**: Return chunk IDs and source references with every retrieved context block so responses remain verifiable.
