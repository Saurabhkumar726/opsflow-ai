import { apiClient } from './apiClient';

export interface KnowledgeDocumentDto {
  id: string;
  knowledgeArticleId?: string | null;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: string;
  createdAt?: string;
}

export interface KnowledgeArticleDto {
  id: string;
  title: string;
  slug: string;
  category: string;
  tags?: string | null;
  contentMarkdown: string;
  status: string;
  viewCount: number;
  helpfulCount: number;
  publishedAtUtc?: string | null;
  documents: KnowledgeDocumentDto[];
}

export interface SaveKnowledgeArticlePayload {
  title: string;
  category: string;
  tags?: string;
  contentMarkdown: string;
  publish: boolean;
}

export const knowledgeService = {
  async listArticles(params?: { q?: string; category?: string }) {
    const { data } = await apiClient.get<KnowledgeArticleDto[]>('/knowledge/articles', { params });
    return data;
  },
  async createArticle(payload: SaveKnowledgeArticlePayload) {
    const { data } = await apiClient.post('/knowledge/articles', payload);
    return data;
  },
  async publishArticle(id: string) {
    const { data } = await apiClient.post(`/knowledge/articles/${id}/publish`);
    return data;
  },
  async markHelpful(id: string) {
    const { data } = await apiClient.post(`/knowledge/articles/${id}/helpful`);
    return data;
  },
  async listDocuments() {
    const { data } = await apiClient.get<KnowledgeDocumentDto[]>('/knowledge/documents');
    return data;
  },
  async uploadDocument(file: File, articleId?: string) {
    const formData = new FormData();
    formData.append('file', file);
    const { data } = await apiClient.post<KnowledgeDocumentDto>('/knowledge/documents', formData, {
      params: articleId ? { articleId } : undefined,
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return data;
  },
};
