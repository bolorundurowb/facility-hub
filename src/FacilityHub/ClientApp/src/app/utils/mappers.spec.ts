import { IssueStatus } from '../models';
import { mapDocumentTypeToText, mapIssueStatusToBadgeClass, mapIssueStatusToText } from './mappers';

describe('mapIssueStatusToBadgeClass', () => {
  it.each([
    [ IssueStatus.FILED, 'status-badge-filed' ],
    [ IssueStatus.VALIDATED, 'status-badge-validated' ],
    [ IssueStatus.REPAIR_SCHEDULED, 'status-badge-repair-scheduled' ],
    [ IssueStatus.REPAIRED, 'status-badge-repaired' ],
    [ IssueStatus.CLOSED, 'status-badge-closed' ],
    [ IssueStatus.DUPLICATE, 'status-badge-duplicate' ],
  ])('maps %s to %s', (status, badgeClass) => {
    expect(mapIssueStatusToBadgeClass(status)).toBe(badgeClass);
  });
});

describe('mapDocumentTypeToText', () => {
  it.each([
    [ 'Affidavit', 'Affidavit' ],
    [ 'Other', 'Other' ],
    [ 'TenancyAgreement', 'Tenancy Agreement' ],
    [ 'TenantInformationSheet', 'Tenant Information Sheet' ],
    [ 'IssueEvidence', 'Issue Evidence' ],
    [ 'RefundProof', 'Refund Proof' ],
  ])('maps %s to %s', (type, text) => {
    expect(mapDocumentTypeToText(type)).toBe(text);
  });

  it('throws for an unknown type', () => {
    expect(() => mapDocumentTypeToText('Passport')).toThrow('Unknown document type');
  });
});

describe('mapIssueStatusToText', () => {
  it('adds a space to RepairScheduled', () => {
    expect(mapIssueStatusToText('RepairScheduled')).toBe('Repair scheduled');
  });

  it.each([ 'Filed', 'Validated', 'Repaired', 'Closed', 'Duplicate' ])('leaves %s unchanged', (status) => {
    expect(mapIssueStatusToText(status)).toBe(status);
  });
});
