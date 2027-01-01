import { DocumentType } from './enums';

export interface DocumentRes {
  id: string;
  type: DocumentType;
  fileName: string;
  mimeType: string;
  url: string;
  fileSize: number;
  createdBy: string;
  createdAt: string;
}

export type RentDuePattern = 'Upfront' | 'Monthly' | 'Quarterly' | 'Annually';

export interface TenancyPeriodRes {
  periodStart: string;
  periodEnd: string;
  paidAt?: string;
  rentAmount?: number;
  currency?: string;
  duePattern?: RentDuePattern;
  payments: { date: string; amount: number }[];
}

export interface RenewTenancyPayload {
  startsAt?: string;
  endsAt?: string;
}

export interface SetRentPayload {
  amount?: number;
  currency?: string;
  duePattern: RentDuePattern;
}

export interface RentPaymentPayload {
  date?: string;
  amount?: number;
}

export interface TenantRes {
  id?: string;
  name?: string;
  emailAddress?: string;
  phoneNumber?: string;
  startsAt?: string;
  endsAt?: string;
  endedAt?: string;
  periods?: TenancyPeriodRes[];
}

export interface LocationRes {
  longitude: number,
  latitude: number
}

export interface RepairCosts {
  estimatedCost?: number | null;
  actualCost?: number | null;
  costCurrency?: string | null;
  invoiceDocumentId?: string | null;
}

export interface IssueRes extends RepairCosts {
  isBuildingWide?: boolean;
  canViewFacility?: boolean;
  canContribute?: boolean;
  maintenanceScheduleId?: string;
  maintenanceDueDate?: string;
  id: string;
  code: string;
  facilityId?: string;
  facilityName?: string;
  occurredAt: string;
  description: string;
  location: string;
  remedialAction?: string;
  status: IssueStatus;
  priority: IssuePriority;
  category: IssueCategory;
  filerTenantId?: string;
  filerUserId?: string;
  filerName?: string;
  filedAt: string;
  repairer?: {
    contractorId?: string;
    emailAddress?: string;
    trade?: string;
    name?: string;
    phoneNumber: string;
  };
  scheduledRepairDate?: string;
  scheduledRepairStartTime?: string;
  scheduledRepairEndTime?: string;
  canClose?: boolean;
  canManage?: boolean;
}

export interface IssueCommentRes {
  id: string;
  body: string;
  authorName?: string;
  createdAt: string;
}

export interface DocumentUploadPayload {
  type?: DocumentType,
  file?: any;
}

export interface PagedRes<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface FacilitySummary {
  parentId?: string;
  isBuilding?: boolean;
  id: string;
  name: string;
  address: string;
  location?: LocationRes;
}

export interface FacilityPortfolioEntry extends FacilitySummary {
  openIssueCount: number;
  canEditLocation: boolean;
}

export type FacilityRole = 'rented' | 'owned' | 'managed';

export interface FacilityListQuery {
  page?: number;
  pageSize?: number;
  search?: string;
  role?: FacilityRole;
}

export interface IssueListQuery {
  page?: number;
  pageSize?: number;
  search?: string;
  status?: IssueStatus;
  facilityId?: string;
  filedFrom?: string;
  filedTo?: string;
}

export enum IssueTransitions {
  VALIDATE = "validate",
  SCHEDULE_REPAIR = "schedule-repair",
  MARK_REPAIRED = "mark-as-repaired",
  MARK_DUPLICATED = "mark-as-duplicate",
  CLOSE = "close",
  REOPEN = "reopen",
}

export enum IssueStatus {
  FILED = 'Filed',
  VALIDATED = 'Validated',
  DUPLICATE = 'Duplicate',
  REPAIR_SCHEDULED = 'RepairScheduled',
  CLOSED = 'Closed',
  REPAIRED = 'Repaired',
}

export enum IssuePriority {
  LOW = 'Low',
  MEDIUM = 'Medium',
  HIGH = 'High',
  EMERGENCY = 'Emergency',
}

export enum IssueCategory {
  PLUMBING = 'Plumbing',
  ELECTRICAL = 'Electrical',
  HEATING_AND_COOLING = 'HeatingAndCooling',
  STRUCTURAL = 'Structural',
  APPLIANCES = 'Appliances',
  OTHER = 'Other',
}

export interface FacilityUnit {
  id: string;
  name: string;
  isArchived: boolean;
  isOccupied: boolean;
  openIssueCount: number;
}

export interface CreateFacilityUnitPayload {
  name: string;
  address?: string;
  location?: LocationRes;
}

export interface MaintenanceSchedulePayload {
  taskName: string;
  category: IssueCategory;
  priority: IssuePriority;
  intervalMonths: number;
  startDate: string;
}

export interface MaintenanceSchedule extends MaintenanceSchedulePayload {
  id: string;
  nextDueDate: string;
  isPaused: boolean;
}
