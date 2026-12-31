import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { IssueDetailsComponent } from './issue-details.component';
import { HttpResponse } from '@angular/common/http';
import { Subject } from 'rxjs';
import { AuthService, IssuesService, NotificationService } from '../../services';
import { ContractorsService } from '../../services/contractors.service';
import { IssueStatus, IssueTransitions } from '../../models';
import { provideTestHttp } from '../../../testing/providers';
import { aDocument, anIssue } from '../../../testing/data';
import { buttonTexts } from '../../../testing/dom';

const ACTIONS = [ 'Mark as duplicate', 'Mark as validated', 'Schedule repair', 'Mark as repaired', 'Change priority', 'Confirm issue resolved', 'Reopen issue' ];

describe('IssueDetailsComponent', () => {
  let harness: RouterTestingHarness;
  let issues: IssuesService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    issues = TestBed.inject(IssuesService);
    vi.spyOn(issues, 'getOne').mockResolvedValue(anIssue());
    vi.spyOn(issues, 'getOneDocuments').mockResolvedValue([ aDocument('d1'), aDocument('d2') ]);
    vi.spyOn(issues, 'getOneLogs').mockResolvedValue([ { transitionedTo: IssueStatus.FILED, loggedAt: '2026-12-01T10:00:00Z' } ]);
    vi.spyOn(issues, 'getOneComments').mockResolvedValue([]);
  });

  const open = async (userId: string, status = IssueStatus.FILED) => {
    TestBed.inject(AuthService).updateUser({ id: userId });
    const canManage = userId !== 'tenant-1';
    vi.mocked(issues.getOne).mockResolvedValue(anIssue({
      status,
      filerUserId: 'tenant-1',
      canManage,
      canClose: !canManage && status === IssueStatus.REPAIRED,
    }));
    harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/dashboard/issues/i1', IssueDetailsComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
    return component;
  };

  const actions = () => buttonTexts(harness.fixture).filter(text => ACTIONS.includes(text));

  it('selects an active contractor when scheduling a repair', async () => {
    const contractor = { id: 'c1', name: 'Adebayo Plumbing', trade: 'Plumbing', phoneNumber: '0800',
      emailAddress: null, notes: null, archived: false };
    vi.spyOn(TestBed.inject(ContractorsService), 'getAll').mockResolvedValue([
      contractor, { ...contractor, id: 'c2', archived: true }
    ]);
    const component = await open('manager-1', IssueStatus.VALIDATED);
    await component.loadContractors();
    expect(component.contractors).toEqual([contractor]);
    component.transitionPayload.contractorId = contractor.id;
    expect(component.selectedContractor).toEqual(contractor);
    const transition = vi.spyOn(issues, 'transition').mockResolvedValue(anIssue({ status: IssueStatus.REPAIR_SCHEDULED }));
    await component.transitionIssue();
    expect(transition).toHaveBeenCalledWith('i1', IssueTransitions.SCHEDULE_REPAIR, { contractorId: 'c1' });
  });

  it('loads the issue named in the URL', async () => {
    const component = await open('manager-1');

    expect(issues.getOne).toHaveBeenCalledWith('i1');
    expect(component.documents).toHaveLength(2);
    expect(component.logs).toHaveLength(1);
    expect(issues.getOneComments).toHaveBeenCalledWith('i1');
    expect(harness.routeNativeElement?.textContent).toContain('ISS-001');
  });

  it('saves the estimate, actual cost and invoice as a manager', async () => {
    const component = await open('manager-1', IssueStatus.REPAIRED);
    const saved = anIssue({ estimatedCost: 150, actualCost: 125, costCurrency: 'NGN', invoiceDocumentId: 'd1' });
    const update = vi.spyOn(issues, 'setRepairCosts').mockResolvedValue(saved);
    component.showCostsModal();
    component.costs = { estimatedCost: 150, actualCost: 125, costCurrency: 'NGN', invoiceDocumentId: 'd1' };
    await component.saveCosts();
    expect(update).toHaveBeenCalledWith('i1', component.costs);
    expect(component.invoiceDocument?.id).toBe('d1');
    expect(component.isCostsModalVisible).toBe(false);
  });

  it('displays building-wide issues in read-only form to a unit tenant', async () => {
    const component = await open('tenant-1');
    component.issue = anIssue({ isBuildingWide: true, canContribute: false, canViewFacility: false, canManage: false });
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('Building-wide issue');
    expect(buttonTexts(harness.fixture)).not.toContain('Add comment');
    expect(buttonTexts(harness.fixture)).not.toContain('Provide evidence');
    expect(harness.routeNativeElement?.querySelector('.facility-link')).toBeNull();
    expect(harness.routeNativeElement?.querySelector('button[aria-label^="Delete "]')).toBeNull();
  });

  it('shows recorded costs to tenants without offering editing', async () => {
    const component = await open('tenant-1');
    component.issue = anIssue({ actualCost: 125, costCurrency: 'NGN', canManage: false });
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('NGN 125.00');
    expect(buttonTexts(harness.fixture)).not.toContain('Edit costs');
  });

  it('shows comments and adds a new one', async () => {
    vi.mocked(issues.getOneComments).mockResolvedValue([
      { id: 'c1', body: 'The leak started this morning.', authorName: 'Ada Lovelace', createdAt: '2026-12-01T10:00:00Z' },
    ]);
    const added = { id: 'c2', body: 'We will send a plumber.', authorName: 'Mary Manager', createdAt: '2026-12-01T11:00:00Z' };
    const addComment = vi.spyOn(issues, 'addComment').mockResolvedValue(added);
    const showSuccess = vi.spyOn(TestBed.inject(NotificationService), 'showSuccess');
    const component = await open('manager-1');

    expect(component.comments).toHaveLength(1);
    expect(harness.routeNativeElement?.textContent).toContain('The leak started this morning.');

    component.commentBody = '  We will send a plumber.  ';
    await component.addComment();

    expect(addComment).toHaveBeenCalledWith('i1', 'We will send a plumber.');
    expect(component.comments.map(comment => comment.id)).toEqual([ 'c1', 'c2' ]);
    expect(component.commentBody).toBe('');
    expect(showSuccess).toHaveBeenCalledWith('Comment added');
  });

  describe('status card', () => {
    const steps = () => Array.from(harness.routeNativeElement!.querySelectorAll('.status-steps .step'));

    it('marks the steps up to the current status as done', async () => {
      await open('manager-1', IssueStatus.REPAIR_SCHEDULED);

      expect(steps().map(step => step.classList.contains('done'))).toEqual([ true, true, true, false, false ]);
      expect(steps()[2].getAttribute('aria-current')).toBe('step');
      expect(steps()[2].textContent).toContain('Repair scheduled');
    });

    it('shows a duplicate issue without the progress steps', async () => {
      await open('manager-1', IssueStatus.DUPLICATE);

      expect(steps()).toHaveLength(0);
      expect(harness.routeNativeElement!.querySelector('.status-badge-duplicate')).not.toBeNull();
    });
  });

  it('formats the scheduled repair window', async () => {
    const component = await open('manager-1', IssueStatus.REPAIR_SCHEDULED);
    component.issue = anIssue({ scheduledRepairDate: '2027-01-05', scheduledRepairStartTime: '09:00:00', scheduledRepairEndTime: '13:30:00' });

    expect(component.scheduledRepairWindow()).toBe('5 Jan 2027, 9:00 am to 1:30 pm');
  });

  it('lets the tenant reopen a repaired issue with a reason', async () => {
    const updated = anIssue({ status: IssueStatus.REPAIR_SCHEDULED });
    const send = vi.spyOn(issues, 'transition').mockResolvedValue(updated);
    const component = await open('tenant-1', IssueStatus.REPAIRED);
    component.showReopenModal();
    component.reopenReason = 'Still leaking';

    await component.reopenIssue();

    expect(send).toHaveBeenCalledWith('i1', IssueTransitions.REOPEN, { reason: 'Still leaking' });
    expect(component.issue).toBe(updated);
    expect(component.isReopenModalVisible).toBe(false);
    expect(issues.getOneLogs).toHaveBeenCalledTimes(2);
  });

  describe('actions offered', () => {
    it.each([
      { status: IssueStatus.FILED, offered: [ 'Mark as duplicate', 'Change priority', 'Mark as validated' ] },
      { status: IssueStatus.VALIDATED, offered: [ 'Change priority', 'Schedule repair' ] },
      { status: IssueStatus.REPAIR_SCHEDULED, offered: [ 'Change priority', 'Mark as repaired' ] },
      { status: IssueStatus.REPAIRED, offered: [ 'Change priority' ] },
      { status: IssueStatus.CLOSED, offered: [ 'Change priority' ] },
      { status: IssueStatus.DUPLICATE, offered: [ 'Change priority' ] },
    ])('to a manager on a $status issue: $offered', async ({ status, offered }) => {
      await open('manager-1', status);

      expect(actions()).toEqual(offered);
    });

    it.each([
      { status: IssueStatus.VALIDATED, offered: [] },
      { status: IssueStatus.REPAIR_SCHEDULED, offered: [] },
      { status: IssueStatus.REPAIRED, offered: [ 'Reopen issue', 'Confirm issue resolved' ] },
      { status: IssueStatus.CLOSED, offered: [] },
      { status: IssueStatus.DUPLICATE, offered: [] },
    ])('to the tenant on a $status issue: $offered', async ({ status, offered }) => {
      await open('tenant-1', status);

      expect(actions()).toEqual(offered);
    });

    it('does not offer Mark as duplicate to the tenant, because the API only allows owners and managers', async () => {
      await open('tenant-1', IssueStatus.FILED);

      expect(actions()).toEqual([]);
    });

    it.each([
      [ 'tenant-1', 'Provide evidence' ],
      [ 'manager-1', 'Upload document' ],
    ])('labels the upload button for %s as "%s"', async (userId, label) => {
      await open(userId);

      expect(buttonTexts(harness.fixture)).toContain(label);
    });
  });
  describe('moving the issue on', () => {
    it.each([
      [ IssueStatus.FILED, IssueTransitions.VALIDATE ],
      [ IssueStatus.VALIDATED, IssueTransitions.SCHEDULE_REPAIR ],
      [ IssueStatus.REPAIR_SCHEDULED, IssueTransitions.MARK_REPAIRED ],
      [ IssueStatus.REPAIRED, IssueTransitions.CLOSE ],
    ])('sends %s issues to the %s endpoint and shows the result', async (status, transition) => {
      const updated = anIssue({ status: IssueStatus.CLOSED });
      const send = vi.spyOn(issues, 'transition').mockResolvedValue(updated);
      const component = await open('manager-1', status);
      component.showTransitionModal();
      component.transitionPayload = { notes: 'Checked' };

      await component.transitionIssue();

      expect(send).toHaveBeenCalledWith('i1', transition, { notes: 'Checked' });
      expect(component.issue).toBe(updated);
      expect(component.isTransitionModalVisible).toBe(false);
      expect(component.isTransitioning).toBe(false);
    });

    it('keeps the form open with the error when the transition fails', async () => {
      vi.spyOn(issues, 'transition').mockRejectedValue('Repairer name is required');
      const component = await open('manager-1', IssueStatus.VALIDATED);
      component.showTransitionModal();

      await component.transitionIssue();

      expect(component.errorMessage).toBe('Repairer name is required');
      expect(component.isTransitionModalVisible).toBe(true);
      expect(component.isTransitioning).toBe(false);
    });

    it('marks the issue as a duplicate', async () => {
      const updated = anIssue({ status: IssueStatus.DUPLICATE });
      const send = vi.spyOn(issues, 'transition').mockResolvedValue(updated);
      const showSuccess = vi.spyOn(TestBed.inject(NotificationService), 'showSuccess');
      const component = await open('manager-1');
      component.showDuplicateModal();
      component.transitionPayload = { notes: 'Same as ISS-000' };

      await component.markAsDuplicate();

      expect(send).toHaveBeenCalledWith('i1', IssueTransitions.MARK_DUPLICATED, { notes: 'Same as ISS-000' });
      expect(component.issue).toBe(updated);
      expect(showSuccess).toHaveBeenCalledWith('Issue marked as duplicate');
    });

    it('lets the tenant confirm the repair, which closes the issue', async () => {
      const updated = anIssue({ status: IssueStatus.CLOSED });
      const send = vi.spyOn(issues, 'transition').mockResolvedValue(updated);
      const component = await open('tenant-1', IssueStatus.REPAIRED);
      component.showCloseModal();

      await component.markAsClosed();

      expect(send).toHaveBeenCalledWith('i1', IssueTransitions.CLOSE, {});
      expect(component.issue).toBe(updated);
      expect(component.isCloseModalVisible).toBe(false);
    });
  });

  describe('documents', () => {
    it('adds an uploaded document once the upload finishes', async () => {
      const events = new Subject<any>();
      const upload = vi.spyOn(issues, 'uploadDocument').mockReturnValue(events);
      const component = await open('tenant-1');
      component.showDocumentModal();
      const file = new File([ 'x' ], 'leak.jpg');
      component.documentSelected({ target: { files: [ file ] } });

      component.uploadDocument();
      expect(upload).toHaveBeenCalledWith('i1', { file });
      expect(component.documents).toHaveLength(2);

      events.next(new HttpResponse({ body: aDocument('d3') }));

      expect(component.documents.map(d => d.id)).toEqual([ 'd3', 'd1', 'd2' ]);
      expect(component.isNewDocModalVisible).toBe(false);
      expect(component.isUploadingDoc).toBe(false);
    });

    it('shows the error when an upload fails', async () => {
      const events = new Subject<any>();
      vi.spyOn(issues, 'uploadDocument').mockReturnValue(events);
      const component = await open('tenant-1');

      component.uploadDocument();
      events.error('File too large');

      expect(component.errorMessage).toBe('File too large');
      expect(component.isUploadingDoc).toBe(false);
    });

    it('asks before deleting a document and deletes it once confirmed', async () => {
      vi.spyOn(issues, 'deleteDocument').mockResolvedValue({ message: 'Document deleted' });
      const component = await open('manager-1');

      component.showDeleteModal(aDocument('d1'));
      expect(component.isDeleteModalVisible).toBe(true);
      expect(issues.deleteDocument).not.toHaveBeenCalled();

      await component.deleteSelectedDocument();

      expect(issues.deleteDocument).toHaveBeenCalledWith('i1', 'd1');
      expect(component.documents.map(d => d.id)).toEqual([ 'd2' ]);
      expect(component.isDeleteModalVisible).toBe(false);
    });

    it('removes a deleted document', async () => {
      vi.spyOn(issues, 'deleteDocument').mockResolvedValue({ message: 'Document deleted' });
      const component = await open('manager-1');

      await component.deleteDocument(aDocument('d1'));

      expect(issues.deleteDocument).toHaveBeenCalledWith('i1', 'd1');
      expect(component.documents.map(d => d.id)).toEqual([ 'd2' ]);
    });

    it('leaves the other documents alone when the same document is deleted twice', async () => {
      vi.spyOn(issues, 'deleteDocument').mockResolvedValue({ message: 'Document deleted' });
      const component = await open('manager-1');

      await Promise.all([ component.deleteDocument(aDocument('d1')), component.deleteDocument(aDocument('d1')) ]);

      expect(component.documents.map(d => d.id)).toEqual([ 'd2' ]);
    });

    it('keeps the document and shows the error when deleting fails', async () => {
      vi.spyOn(issues, 'deleteDocument').mockRejectedValue('Not allowed');
      const showError = vi.spyOn(TestBed.inject(NotificationService), 'showError');
      const component = await open('manager-1');

      await component.deleteDocument(aDocument('d1'));

      expect(component.documents).toHaveLength(2);
      expect(showError).toHaveBeenCalledWith('Not allowed');
    });
  });
});
