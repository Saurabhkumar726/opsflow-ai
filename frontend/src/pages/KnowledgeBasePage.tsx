import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { BookOpen, FileText, Plus, Search, Sparkles, ThumbsUp, Upload } from 'lucide-react';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { aiService, type RagAnswerDto } from '../services/aiService';
import { knowledgeService } from '../services/knowledgeService';

function KnowledgeBaseContent() {
  const queryClient = useQueryClient();
  const [search, setSearch] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('');
  const [showCreate, setShowCreate] = useState(false);
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState('Operations');
  const [tags, setTags] = useState('');
  const [contentMarkdown, setContentMarkdown] = useState('');
  const [publishNow, setPublishNow] = useState(true);
  const [ragQuestion, setRagQuestion] = useState('');
  const [ragAnswer, setRagAnswer] = useState<RagAnswerDto | null>(null);

  const articlesQuery = useQuery({
    queryKey: ['kb-articles', search, selectedCategory],
    queryFn: () =>
      knowledgeService.listArticles({
        q: search || undefined,
        category: selectedCategory || undefined,
      }),
  });

  const docsQuery = useQuery({
    queryKey: ['kb-documents'],
    queryFn: knowledgeService.listDocuments,
  });

  const createMutation = useMutation({
    mutationFn: knowledgeService.createArticle,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['kb-articles'] });
      setTitle('');
      setTags('');
      setContentMarkdown('');
      setShowCreate(false);
    },
  });

  const helpfulMutation = useMutation({
    mutationFn: knowledgeService.markHelpful,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['kb-articles'] }),
  });

  const publishMutation = useMutation({
    mutationFn: knowledgeService.publishArticle,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['kb-articles'] }),
  });

  const uploadMutation = useMutation({
    mutationFn: (file: File) => knowledgeService.uploadDocument(file),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['kb-documents'] }),
  });

  const askRagMutation = useMutation({
    mutationFn: (question: string) => aiService.askKnowledge(question),
    onSuccess: (data) => setRagAnswer(data),
  });

  const handleCreate = (e: FormEvent) => {
    e.preventDefault();
    if (!title.trim() || !contentMarkdown.trim()) return;
    createMutation.mutate({
      title: title.trim(),
      category: category.trim() || 'General',
      tags: tags.trim() || undefined,
      contentMarkdown: contentMarkdown.trim(),
      publish: publishNow,
    });
  };

  if (articlesQuery.isLoading) return <StateView status="loading" />;
  if (articlesQuery.isError) {
    return (
      <StateView
        status="error"
        title="Unable to load knowledge base"
        onRetry={() => articlesQuery.refetch()}
      />
    );
  }

  const articles = articlesQuery.data ?? [];
  const documents = docsQuery.data ?? [];

  return (
    <div className="space-y-8">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
            Knowledge Base &amp; Documents
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Search operational runbooks, troubleshooting guides, and indexed reference documents.
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="inline-flex cursor-pointer items-center gap-1.5 rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-xs font-medium text-[var(--color-text-primary)] hover:border-[var(--color-primary)]">
            <Upload className="h-3.5 w-3.5" />
            <span>{uploadMutation.isPending ? 'Uploading...' : 'Upload Document'}</span>
            <input
              type="file"
              accept=".txt,.md,.pdf,.json,.csv,.log"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (file) uploadMutation.mutate(file);
              }}
            />
          </label>
          <button
            type="button"
            onClick={() => setShowCreate((v) => !v)}
            className="inline-flex items-center gap-1.5 rounded-lg bg-[var(--color-primary)] px-3.5 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)]"
          >
            <Plus className="h-3.5 w-3.5" />
            New Article
          </button>
        </div>
      </div>

      <section className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-3">
        <div className="flex items-center gap-2">
          <Sparkles className="h-4 w-4 text-[var(--color-primary)]" />
          <h2 className="text-sm font-semibold text-[var(--color-text-primary)]">
            AI Knowledge Assistant (RAG)
          </h2>
        </div>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (ragQuestion.trim()) askRagMutation.mutate(ragQuestion.trim());
          }}
          className="flex flex-col gap-2 sm:flex-row"
        >
          <input
            type="text"
            value={ragQuestion}
            onChange={(e) => setRagQuestion(e.target.value)}
            placeholder="Ask a question across your runbooks and uploaded documents..."
            className="flex-1 rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-2 text-sm text-[var(--color-text-primary)]"
          />
          <button
            type="submit"
            disabled={askRagMutation.isPending}
            className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)] disabled:opacity-50"
          >
            {askRagMutation.isPending ? 'Searching...' : 'Ask Assistant'}
          </button>
        </form>
        {ragAnswer && (
          <div className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-3.5 text-xs space-y-2">
            <p className="text-[var(--color-text-primary)]">{ragAnswer.answer}</p>
            {ragAnswer.citations.length > 0 && (
              <div className="flex flex-wrap gap-1.5 pt-1">
                {ragAnswer.citations.map((c, idx) => (
                  <span
                    key={`${c.sourceId}-${idx}`}
                    className="rounded border border-[var(--color-border)] bg-[var(--color-surface)] px-2 py-0.5 text-[11px] text-[var(--color-text-secondary)]"
                  >
                    [{idx + 1}] {c.sourceTitle} ({Math.round(c.score * 100)}%)
                  </span>
                ))}
              </div>
            )}
          </div>
        )}
      </section>

      <div className="flex flex-col gap-3 sm:flex-row">
        <div className="relative flex-1">
          <Search className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-[var(--color-text-secondary)]" />
          <input
            type="search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search articles, tags, or runbooks..."
            className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] py-2 pl-9 pr-3 text-sm text-[var(--color-text-primary)]"
          />
        </div>
        <select
          value={selectedCategory}
          onChange={(e) => setSelectedCategory(e.target.value)}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-sm text-[var(--color-text-primary)]"
        >
          <option value="">All Categories</option>
          <option value="Network">Network</option>
          <option value="Operations">Operations</option>
          <option value="Security">Security</option>
          <option value="General">General</option>
        </select>
      </div>

      {showCreate && (
        <form
          onSubmit={handleCreate}
          className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-3"
        >
          <h2 className="text-sm font-semibold text-[var(--color-text-primary)]">
            Create Knowledge Article
          </h2>
          <div className="grid gap-3 sm:grid-cols-3">
            <input
              type="text"
              required
              placeholder="Article Title"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-2 text-sm"
            />
            <input
              type="text"
              required
              placeholder="Category (e.g. Operations)"
              value={category}
              onChange={(e) => setCategory(e.target.value)}
              className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-2 text-sm"
            />
            <input
              type="text"
              placeholder="Tags (comma separated)"
              value={tags}
              onChange={(e) => setTags(e.target.value)}
              className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-2 text-sm"
            />
          </div>
          <textarea
            rows={5}
            required
            placeholder="Write markdown runbook or guide..."
            value={contentMarkdown}
            onChange={(e) => setContentMarkdown(e.target.value)}
            className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] p-3 font-mono text-xs"
          />
          <div className="flex items-center justify-between">
            <label className="inline-flex items-center gap-2 text-xs text-[var(--color-text-secondary)]">
              <input
                type="checkbox"
                checked={publishNow}
                onChange={(e) => setPublishNow(e.target.checked)}
              />
              Publish immediately
            </label>
            <button
              type="submit"
              disabled={createMutation.isPending}
              className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)]"
            >
              Save Article
            </button>
          </div>
        </form>
      )}

      {articles.length === 0 ? (
        <StateView status="empty" title="No knowledge articles match your search" />
      ) : (
        <div className="grid gap-4 lg:grid-cols-2">
          {articles.map((article) => (
            <article
              key={article.id}
              className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-3"
            >
              <div className="flex items-start justify-between gap-2">
                <div className="flex items-center gap-2">
                  <BookOpen className="h-4 w-4 text-[var(--color-primary)]" />
                  <div>
                    <h2 className="font-semibold text-[var(--color-text-primary)]">{article.title}</h2>
                    <p className="text-xs text-[var(--color-text-secondary)]">
                      {article.category} · {article.status}
                    </p>
                  </div>
                </div>
                {article.status !== 'Published' && (
                  <button
                    type="button"
                    onClick={() => publishMutation.mutate(article.id)}
                    className="rounded-lg border border-[var(--color-border)] px-2.5 py-1 text-xs font-medium hover:border-[var(--color-primary)]"
                  >
                    Publish
                  </button>
                )}
              </div>

              <pre className="whitespace-pre-wrap rounded-lg bg-[var(--color-background-secondary)] p-3 text-xs text-[var(--color-text-primary)]">
                {article.contentMarkdown}
              </pre>

              <div className="flex items-center justify-between text-xs text-[var(--color-text-secondary)]">
                <span>{article.tags ?? 'general'}</span>
                <button
                  type="button"
                  onClick={() => helpfulMutation.mutate(article.id)}
                  className="inline-flex items-center gap-1 rounded-lg border border-[var(--color-border)] px-2.5 py-1 hover:border-[var(--color-primary)]"
                >
                  <ThumbsUp className="h-3.5 w-3.5" />
                  Helpful ({article.helpfulCount})
                </button>
              </div>
            </article>
          ))}
        </div>
      )}

      <section className="space-y-3">
        <h2 className="text-lg font-semibold text-[var(--color-text-primary)]">
          Uploaded Documents
        </h2>
        {documents.length === 0 ? (
          <StateView status="empty" title="No documents uploaded yet" />
        ) : (
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {documents.map((doc) => (
              <div
                key={doc.id}
                className="flex items-center justify-between rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-3.5 text-xs"
              >
                <div className="flex items-center gap-2.5 min-w-0">
                  <FileText className="h-4 w-4 shrink-0 text-[var(--color-primary)]" />
                  <div className="truncate">
                    <p className="truncate font-medium text-[var(--color-text-primary)]">{doc.fileName}</p>
                    <p className="text-[11px] text-[var(--color-text-secondary)]">
                      {Math.max(1, Math.round(doc.sizeBytes / 1024))} KB · {doc.status}
                    </p>
                  </div>
                </div>
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}

export function KnowledgeBasePage() {
  return (
    <RequirePermission permission="Knowledge.Read">
      <KnowledgeBaseContent />
    </RequirePermission>
  );
}
