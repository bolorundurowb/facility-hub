import { IssueStatus } from '../models';
import { mapDocumentTypeToText, mapIssueStatusToColour, mapIssueStatusToText } from './mappers';

describe('mapIssueStatusToColour', () => {
  it.each([
    [ IssueStatus.FILED, 'info' ],
    [ IssueStatus.VALIDATED, 'primary' ],
    [ IssueStatus.REPAIR_SCHEDULED, 'primary' ],
    [ IssueStatus.REPAIRED, 'success' ],
    [ IssueStatus.CLOSED, 'success' ],
    [ IssueStatus.DUPLICATE, 'secondary' ],
  ])('maps %s to %s', (status, colour) => {
    expect(mapIssueStatusToColour(status)).toBe(colour);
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
    expect(mapIssueStatusToText('RepairScheduled')).toBe('Repair Scheduled');
  });

  it.each([ 'Filed', 'Validated', 'Repaired', 'Closed', 'Duplicate' ])('leaves %s unchanged', (status) => {
    expect(mapIssueStatusToText(status)).toBe(status);
  });
});
