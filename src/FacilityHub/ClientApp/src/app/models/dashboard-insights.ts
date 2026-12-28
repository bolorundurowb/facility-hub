import { IssueStatus } from './types';

export interface DashboardInsightsRes {
  leaseExpiryWindowDays: number;
  overdueThresholdDays: number;
  resolutionWindowDays: number;
  upcomingLeaseExpiries: LeaseExpiryInsight[];
  openIssuesByStatus: OpenIssueStatusInsight[];
  averageResolutionDays: number | null;
  closedIssueCount: number;
}

export interface LeaseExpiryInsight {
  facilityId: string;
  facilityName: string;
  tenantName: string;
  periodEnd: string;
  daysUntilExpiry: number;
}

export interface OpenIssueStatusInsight {
  status: IssueStatus;
  issues: OpenIssueInsight[];
}

export interface OpenIssueInsight {
  issueId: string;
  code: string;
  facilityName: string;
  ageDays: number;
  daysInStatus: number;
  isOverdue: boolean;
}
