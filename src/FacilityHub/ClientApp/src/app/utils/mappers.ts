import { IssueCategory, IssuePriority, IssueStatus } from '../models';

export const mapIssueStatusToBadgeClass = (status: IssueStatus | string): string => {
  if (status === IssueStatus.VALIDATED) {
    return 'status-badge-validated';
  }

  if (status === IssueStatus.REPAIR_SCHEDULED) {
    return 'status-badge-repair-scheduled';
  }

  if (status === IssueStatus.REPAIRED) {
    return 'status-badge-repaired';
  }

  if (status === IssueStatus.CLOSED) {
    return 'status-badge-closed';
  }

  if (status === IssueStatus.DUPLICATE) {
    return 'status-badge-duplicate';
  }

  return 'status-badge-filed';
};

export const mapDocumentTypeToText = (type: string): string => {
  if ([ 'Affidavit', 'Other' ].includes(type)) {
    return type;
  } else if (type === 'TenancyAgreement') {
    return 'Tenancy Agreement';
  } else if (type === 'TenantInformationSheet') {
    return 'Tenant Information Sheet';
  } else if (type === 'IssueEvidence') {
    return 'Issue Evidence';
  } else if (type === 'RefundProof') {
    return 'Refund Proof';
  }

  throw new Error('Unknown document type');
};

export const mapIssueStatusToText = (status: string): string => {
  if (status === 'RepairScheduled') {
    return 'Repair scheduled';
  }

  return status;
};

export const mapIssuePriorityToColour = (priority: IssuePriority): string => {
  if (priority === IssuePriority.EMERGENCY) {
    return 'danger';
  } else if (priority === IssuePriority.HIGH) {
    return 'warning';
  } else if (priority === IssuePriority.LOW) {
    return 'secondary';
  } else {
    return 'info';
  }
};

export const mapIssueCategoryToText = (category: IssueCategory | string): string => {
  if (category === IssueCategory.HEATING_AND_COOLING) {
    return 'Heating and cooling';
  } else {
    return category;
  }
};
