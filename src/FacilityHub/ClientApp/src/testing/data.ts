import { DocumentRes, DocumentType, IssueCategory, IssuePriority, IssueRes, IssueStatus } from '../app/models';

export const anIssue = (overrides: Partial<IssueRes> = {}): IssueRes => ({
  id: 'i1',
  code: 'ISS-001',
  facilityId: 'f1',
  facilityName: 'Block A',
  occurredAt: '2026-12-01T09:00:00Z',
  description: 'Leaking tap',
  location: 'Kitchen',
  status: IssueStatus.FILED,
  priority: IssuePriority.MEDIUM,
  category: IssueCategory.PLUMBING,
  filerUserId: 'tenant-1',
  filerName: 'Ada Lovelace',
  filedAt: '2026-12-01T10:00:00Z',
  ...overrides,
});

export const aDocument = (id: string, overrides: Partial<DocumentRes> = {}): DocumentRes => ({
  id,
  type: DocumentType.OTHER,
  fileName: `${id}.pdf`,
  mimeType: 'application/pdf',
  url: `https://files.example.com/${id}.pdf`,
  fileSize: 1024,
  createdBy: 'Ada Lovelace',
  createdAt: '2026-12-01T10:00:00Z',
  ...overrides,
});
