import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { DocumentRes, DocumentUploadPayload, IssueCommentRes, IssuePriority, RepairCosts, IssueRes, IssueStatus, IssueTransitions } from '../../models';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute } from '@angular/router';
import { FileDownloadService, IssuesService, NotificationService } from '../../services';
import {
  mapDocumentTypeToText,
  mapIssueCategoryToText,
  mapIssueStatusToBadgeClass,
  mapIssueStatusToText
} from '../../utils';
import { Contractor, ContractorsService } from '../../services/contractors.service';
import { HttpEventType } from '@angular/common/http';

interface TransitionIssuePayload {
  repairCosts?: RepairCosts;
  notes?: string;
  contractorId?: string;
  repairerName?: string;
  repairerPhoneNumber?: string;
  scheduledRepairDate?: string;
  scheduledRepairStartTime?: string;
  scheduledRepairEndTime?: string;
}

interface IssueEntryRes {
  transitionedFrom?: IssueStatus;
  transitionedTo: IssueStatus;
  notes?: string;
  loggedAt: string;
}

@Component({
    selector: 'fh-dashboard-issue-details',
    templateUrl: './issue-details.component.html',
    styleUrl: './issue-details.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class IssueDetailsComponent implements OnInit {
  isLoading = true;
  loadError: string | undefined;

  issueId?: string;
  issue?: IssueRes;
  isTenant = true;
  canClose = false;
  documents: Array<DocumentRes> = [];
  logs: Array<IssueEntryRes> = [];
  comments: Array<IssueCommentRes> = [];
  commentBody = '';
  isAddingComment = false;
  commentError?: string;

  hasError = false;
  errorMessage?: string;

  isNewDocModalVisible = false;
  isUploadingDoc = false;
  newDocPayload: DocumentUploadPayload = {};

  contractors: Contractor[] = [];
  contractorsLoading = false;
  contractorLoadError = false;
  isTransitioning = false;
  isTransitionModalVisible = false;
  transitionPayload: TransitionIssuePayload = {};

  isDuplicateModalVisible = false;
  isCloseModalVisible = false;
  isReopenModalVisible = false;
  reopenReason = '';

  isDeleteModalVisible = false;
  documentToDelete?: DocumentRes;

  isCostsModalVisible = false;
  isSavingCosts = false;
  costs: RepairCosts = {};

  get invoiceDocument(): DocumentRes | undefined {
    return this.documents.find(document => document.id === this.issue?.invoiceDocumentId);
  }

  showCostsModal() {
    this.costs = {
      estimatedCost: this.issue?.estimatedCost,
      actualCost: this.issue?.actualCost,
      costCurrency: this.issue?.costCurrency,
      invoiceDocumentId: this.issue?.invoiceDocumentId
    };
    this.hasError = false;
    this.isCostsModalVisible = true;
  }

  async saveCosts() {
    this.isSavingCosts = true;
    this.hasError = false;
    try {
      this.issue = await this.issueService.setRepairCosts(this.issueId!, {
        ...this.costs,
        costCurrency: this.costs.costCurrency?.trim() || null,
        invoiceDocumentId: this.costs.invoiceDocumentId || null
      });
      this.applyIssuePermissions();
      this.isCostsModalVisible = false;
      this.notificationService.showSuccess('Repair costs updated');
    } catch (e) {
      this.hasError = true;
      this.errorMessage = e as string;
    } finally {
      this.isSavingCosts = false;
    }
  }

  isPriorityModalVisible = false;
  isUpdatingPriority = false;
  selectedPriority?: IssuePriority;

  constructor(title: Title, private route: ActivatedRoute, private downloadService: FileDownloadService, private issueService: IssuesService,
              private notificationService: NotificationService, private contractorsService: ContractorsService) {
    title.setTitle('Issue details | Facility Hub');
  }

  protected readonly mapDocumentTypeToText = mapDocumentTypeToText;
  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;
  protected readonly mapIssueCategoryToText = mapIssueCategoryToText;
  protected readonly issuePriorities = Object.values(IssuePriority);
  protected readonly steps = [
    IssueStatus.FILED,
    IssueStatus.VALIDATED,
    IssueStatus.REPAIR_SCHEDULED,
    IssueStatus.REPAIRED,
    IssueStatus.CLOSED
  ];

  get currentStep(): number {
    return this.issue ? this.steps.indexOf(this.issue.status) : -1;
  }

  get isDuplicate(): boolean {
    return this.issue?.status === IssueStatus.DUPLICATE;
  }

  get uploadLabel(): string {
    return this.isTenant ? 'Provide evidence' : 'Upload document';
  }

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      const issueId = this.route.snapshot.params['issueId'];

      this.issue = await this.issueService.getOne(issueId);
      this.documents = await this.issueService.getOneDocuments(issueId);
      this.logs = await this.issueService.getOneLogs(issueId);
      this.comments = await this.issueService.getOneComments(issueId);

      this.issueId = issueId;
      this.applyIssuePermissions();
    } catch (e: any) {
      this.issue = undefined;
      this.loadError = typeof e === 'string' ? e : 'The issue could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  async addComment() {
    const body = this.commentBody.trim();
    if (!body) {
      return;
    }

    this.isAddingComment = true;
    this.commentError = undefined;

    try {
      const comment = await this.issueService.addComment(this.issueId!, body);
      this.comments = [...this.comments, comment];
      this.commentBody = '';
      this.notificationService.showSuccess('Comment added');
    } catch (e) {
      this.commentError = e as string;
    } finally {
      this.isAddingComment = false;
    }
  }

  showDocumentModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.newDocPayload = {};
    this.isNewDocModalVisible = true;
  }

  dismissDocumentModal() {
    this.isNewDocModalVisible = false;
    this.newDocPayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  documentSelected(event: any) {
    this.newDocPayload.file = event.target.files[0];
  }

  uploadDocument() {
    this.isUploadingDoc = true;
    this.hasError = false;

    this.issueService.uploadDocument(this.issueId!, this.newDocPayload)
      .subscribe({
        next: (event) => {
          if (event.type === HttpEventType.Response) {
            const document = event.body as DocumentRes;
            this.documents.unshift(document);

            this.dismissDocumentModal();

            this.notificationService.showSuccess('Document uploaded successfully');
            this.isUploadingDoc = false;
          }
        }, error: (err) => {
          this.errorMessage = err as string;
          this.hasError = true;
          this.isUploadingDoc = false;
        }
      });
  }

  async downloadFile(document: DocumentRes) {
    this.downloadService.downloadFile(
      document.url,
      `${document.id}-${document.fileName}`
    );
  }

  showDeleteModal(document: DocumentRes) {
    this.documentToDelete = document;
    this.isDeleteModalVisible = true;
  }

  dismissDeleteModal() {
    this.isDeleteModalVisible = false;
    this.documentToDelete = undefined;
  }

  async deleteSelectedDocument() {
    const document = this.documentToDelete;
    this.dismissDeleteModal();

    if (document) {
      await this.deleteDocument(document);
    }
  }

  async deleteDocument(document: DocumentRes) {
    try {
      const response = await this.issueService.deleteDocument(this.issueId!, document.id);

      this.documents = this.documents.filter(doc => doc.id !== document.id);
      if (this.issue?.invoiceDocumentId === document.id) {
        this.issue.invoiceDocumentId = null;
      }

      this.notificationService.showSuccess(response.message);
    } catch (e) {
      this.notificationService.showError(e as string);
    }
  }

  transitionAvailable(): boolean {
    return !([ IssueStatus.DUPLICATE, IssueStatus.CLOSED ].includes(this.issue?.status!));
  }

  canAdminTransition(): boolean {
    return !([ IssueStatus.DUPLICATE, IssueStatus.REPAIRED, IssueStatus.CLOSED ].includes(this.issue?.status!));
  }

  showTransitionModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.transitionPayload = {};
    if (this.issue?.status === IssueStatus.VALIDATED || this.issue?.status === IssueStatus.REPAIR_SCHEDULED) {
      this.transitionPayload.repairCosts = {
        estimatedCost: this.issue.estimatedCost,
        actualCost: this.issue.actualCost,
        costCurrency: this.issue.costCurrency,
        invoiceDocumentId: this.issue.invoiceDocumentId
      };
    }
    this.isTransitionModalVisible = true;
    if (this.issue?.status === IssueStatus.VALIDATED) void this.loadContractors();
  }

  get selectedContractor() {
    return this.contractors.find(c => c.id === this.transitionPayload.contractorId);
  }

  async loadContractors() {
    this.contractorsLoading = true;
    this.contractorLoadError = false;
    this.contractors = [];
    try {
      this.contractors = (await this.contractorsService.getAll()).filter(c => !c.archived);
    } catch {
      this.contractorLoadError = true;
    } finally {
      this.contractorsLoading = false;
    }
  }

  dismissTransitionModal() {
    this.isTransitionModalVisible = false;
    this.transitionPayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async transitionIssue() {
    this.isTransitioning = true;

    try {
      const response = await this.issueService.transition(this.issueId!, this.getTransitionStatus()!,
        this.scheduleRepairPayload());

      this.dismissTransitionModal();
      this.notificationService.showSuccess('Issue status successfully updated');

      this.issue = response;
      this.applyIssuePermissions();
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isTransitioning = false;
    }
  }

  getTransitionButtonText(): string | null {
    const transition = this.getTransitionStatus();

    if (transition === IssueTransitions.VALIDATE) {
      return 'Mark as validated';
    }

    if (transition === IssueTransitions.SCHEDULE_REPAIR) {
      return 'Schedule repair';
    }

    if (transition === IssueTransitions.MARK_REPAIRED) {
      return 'Mark as repaired';
    }

    if (transition === IssueTransitions.CLOSE) {
      return 'Confirm repair done';
    }

    return null;
  }

  canBeMarkedAsDuplicated(): boolean {
    return !this.isTenant && this.issue?.status === 'Filed';
  }

  showDuplicateModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.transitionPayload = {};
    this.isDuplicateModalVisible = true;
  }

  dismissDuplicateModal() {
    this.isDuplicateModalVisible = false;
    this.transitionPayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async markAsDuplicate() {
    this.isTransitioning = true;

    try {
      const response = await this.issueService.transition(this.issueId!, IssueTransitions.MARK_DUPLICATED, this.transitionPayload);

      this.dismissDuplicateModal();
      this.notificationService.showSuccess('Issue marked as duplicate');

      this.issue = response;
      this.applyIssuePermissions();
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isTransitioning = false;
    }
  }

  showCloseModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.isCloseModalVisible = true;
  }

  dismissCloseModal() {
    this.isCloseModalVisible = false;
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async markAsClosed() {
    this.isTransitioning = true;

    try {
      const response = await this.issueService.transition(this.issueId!, IssueTransitions.CLOSE, {});

      this.dismissCloseModal();
      this.notificationService.showSuccess('Issue closed');

      this.issue = response;
      this.applyIssuePermissions();
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isTransitioning = false;
    }
  }

  showReopenModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.reopenReason = '';
    this.isReopenModalVisible = true;
  }

  dismissReopenModal() {
    this.isReopenModalVisible = false;
    this.reopenReason = '';
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async reopenIssue() {
    this.isTransitioning = true;

    try {
      const response = await this.issueService.transition(this.issueId!, IssueTransitions.REOPEN, {
        reason: this.reopenReason
      });

      this.dismissReopenModal();
      this.notificationService.showSuccess('Issue reopened');

      this.issue = response;
      this.applyIssuePermissions();
      this.logs = await this.issueService.getOneLogs(this.issueId!);
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isTransitioning = false;
    }
  }

  showPriorityModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.selectedPriority = this.issue?.priority;
    this.isPriorityModalVisible = true;
  }

  dismissPriorityModal() {
    this.isPriorityModalVisible = false;
    this.selectedPriority = undefined;
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async updatePriority() {
    this.isUpdatingPriority = true;
    this.hasError = false;

    try {
      const response = await this.issueService.updatePriority(this.issueId!, this.selectedPriority!);

      this.dismissPriorityModal();
      this.notificationService.showSuccess('Issue priority successfully updated');

      this.issue = response;
      this.applyIssuePermissions();
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isUpdatingPriority = false;
    }
  }

  scheduledRepairWindow(): string {
    const issue = this.issue;
    if (!issue?.scheduledRepairDate) {
      return '';
    }

    const date = this.formatRepairDate(issue.scheduledRepairDate);
    const start = this.formatRepairTime(issue.scheduledRepairDate, issue.scheduledRepairStartTime);
    const end = this.formatRepairTime(issue.scheduledRepairDate, issue.scheduledRepairEndTime);

    if (start && end) {
      return `${date}, ${start} to ${end}`;
    }

    if (start) {
      return `${date} from ${start}`;
    }

    if (end) {
      return `${date} until ${end}`;
    }

    return date;
  }

  private applyIssuePermissions() {
    this.canClose = this.issue?.canClose === true;
    this.isTenant = this.issue?.canManage !== true;
  }

  private scheduleRepairPayload(): TransitionIssuePayload {
    const payload: TransitionIssuePayload = { ...this.transitionPayload };

    if (!payload.scheduledRepairDate) {
      delete payload.scheduledRepairDate;
    }

    if (!payload.scheduledRepairStartTime) {
      delete payload.scheduledRepairStartTime;
    }

    if (!payload.scheduledRepairEndTime) {
      delete payload.scheduledRepairEndTime;
    }

    const costs = payload.repairCosts;
    if (costs) {
      costs.costCurrency = costs.costCurrency?.trim() || null;
      costs.invoiceDocumentId = costs.invoiceDocumentId || null;
      if (costs.estimatedCost == null && costs.actualCost == null && !costs.costCurrency && !costs.invoiceDocumentId) {
        delete payload.repairCosts;
      }
    }
    return payload;
  }

  private formatRepairDate(value: string): string {
    return new Intl.DateTimeFormat([ 'en-NG', 'en-GB' ], {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      timeZone: 'UTC'
    }).format(new Date(`${value}T00:00:00Z`));
  }

  private formatRepairTime(date: string, time?: string): string | undefined {
    if (!time) {
      return undefined;
    }

    return new Intl.DateTimeFormat([ 'en-NG', 'en-GB' ], {
      hour: 'numeric',
      minute: '2-digit',
      hour12: true,
      timeZone: 'UTC'
    }).format(new Date(`${date}T${time}Z`)).toLowerCase();
  }

  private getTransitionStatus(): IssueTransitions | null {
    if (this.issue?.status === IssueStatus.FILED) {
      return IssueTransitions.VALIDATE;
    }

    if (this.issue?.status === IssueStatus.VALIDATED) {
      return IssueTransitions.SCHEDULE_REPAIR;
    }

    if (this.issue?.status === IssueStatus.REPAIR_SCHEDULED) {
      return IssueTransitions.MARK_REPAIRED;
    }

    if (this.issue?.status === IssueStatus.REPAIRED) {
      return IssueTransitions.CLOSE;
    }

    return null;
  }
}
