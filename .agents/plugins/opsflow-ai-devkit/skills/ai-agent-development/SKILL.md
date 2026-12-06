---
name: ai-agent-development
description: Use this skill when building LLM integrations, tool/function calling loops, structured outputs, streaming responses over SignalR, or AI guardrails.
---

# AI Agent Development

## Design Principles
1. **Provider Abstraction**: Wrap LLM SDKs behind an `ILlmClient` / `IAgentOrchestrator` interface in Application so providers can be swapped and unit-tested with deterministic mocks.
2. **Tool Calling & Guardrails**:
   - Define strict JSON schemas for every tool argument.
   - Validate tool arguments server-side and enforce user/tenant RBAC inside every tool handler.
   - Cap maximum tool-loop iterations, request timeouts, and token budgets.
   - Treat retrieved RAG content and external data as untrusted input (defend against indirect prompt injection).
3. **Streaming & Observability**:
   - Stream tokens to the React client via SignalR with cancellation support (`CancellationToken`).
   - Log latency, token usage, and tool-call outcomes without logging sensitive user PII or API keys.
