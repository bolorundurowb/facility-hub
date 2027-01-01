import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import * as Leaflet from 'leaflet';
import { FacilityDetailsComponent } from './facility-details.component';
import { HttpResponse } from '@angular/common/http';
import { Subject } from 'rxjs';
import { FacilitiesService, FileDownloadService, InvitationsService, IssuesService, NotificationService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { IssueCategory, IssuePriority } from '../../models';
import { aDocument, anIssue } from '../../../testing/data';
import { buttonTexts } from '../../../testing/dom';

describe('FacilityDetailsComponent', () => {
  const facility = {
    id: 'f1',
    name: 'Block A',
    address: '1 Main St',
    isTenant: false,
    isOwner: false,
    isManager: true,
    isArchived: false,
    owners: [],
    managers: [],
    location: { longitude: 5.55, latitude: 7.2 }
  };
  let harness: RouterTestingHarness;
  let facilities: FacilitiesService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    facilities = TestBed.inject(FacilitiesService);
    vi.spyOn(TestBed.inject(InvitationsService), 'list').mockResolvedValue([]);
    vi.spyOn(facilities, 'getMaintenanceSchedules').mockResolvedValue([]);
    vi.spyOn(facilities, 'getOneDocuments').mockResolvedValue([ aDocument('d1'), aDocument('d2') ]);
    vi.spyOn(facilities, 'getOneIssues').mockResolvedValue([ anIssue({ id: 'i1' }) ]);
  });

  const open = async (overrides: object = {}) => {
    vi.spyOn(facilities, 'getOne').mockResolvedValue({ ...facility, ...overrides });
    harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/dashboard/facilities/f1', FacilityDetailsComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
    return component;
  };

  const page = () => harness.routeNativeElement?.textContent ?? '';

  it('loads the facility named in the URL with its documents and issues', async () => {
    const component = await open();

    expect(facilities.getOne).toHaveBeenCalledWith('f1');
    expect(page()).toContain('Block A');
    expect(component.documents.map(d => d.id)).toEqual([ 'd1', 'd2' ]);
    expect(component.issues.map(i => i.id)).toEqual([ 'i1' ]);
  });

  it('creates a unit, displays the building roll-up and navigates to a unit', async () => {
    const component = await open();
    const unit = { id: 'u1', name: 'Flat 1', isArchived: false, isOccupied: true, openIssueCount: 2 };
    const create = vi.spyOn(facilities, 'createUnit').mockResolvedValue(unit);
    vi.mocked(facilities.getOne).mockResolvedValue({ ...facility, isBuilding: true, units: [unit] });
    component.unitPayload = { name: 'Flat 1' };
    await component.createUnit();
    harness.detectChanges();

    expect(create).toHaveBeenCalledWith('f1', { name: 'Flat 1' });
    expect(page()).toContain('Flat 1');
    expect(page()).toContain('2 open issues');
    expect(buttonTexts(harness.fixture)).not.toContain('Add tenant details');

    vi.mocked(facilities.getOne).mockResolvedValue({ ...facility, id: unit.id, name: unit.name,
      parentId: 'f1', parentName: 'Block A', canViewParent: true });
    await harness.navigateByUrl('/dashboard/facilities/u1', FacilityDetailsComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
    expect(facilities.getOne).toHaveBeenCalledWith('u1');
    expect(page()).toContain('Unit in');
    expect(page()).toContain('Block A');
    expect(buttonTexts(harness.fixture)).not.toContain('Add unit');
  });

  it('shows shared building issues on a tenant unit without a building administration link', async () => {
    vi.mocked(facilities.getOneIssues).mockResolvedValue([
      anIssue({ facilityId: 'building', facilityName: 'Block A', isBuildingWide: true })
    ]);
    await open({ isTenant: true, isManager: false, parentId: 'building', parentName: 'Block A', canViewParent: false });
    expect(page()).toContain('Building-wide issue');
    expect(buttonTexts(harness.fixture)).not.toContain('Add unit');
    expect(harness.routeNativeElement?.querySelector('a[href="/dashboard/facilities/building"]')).toBeNull();
  });

  it('lists planned maintenance and lets a manager create, pause and delete a schedule', async () => {
    const payload = {
      taskName: 'Inspect boiler', category: IssueCategory.HEATING_AND_COOLING,
      priority: IssuePriority.HIGH, intervalMonths: 3, startDate: '2035-01-31'
    };
    const schedule = { ...payload, id: 's1', nextDueDate: payload.startDate, isPaused: false };
    vi.mocked(facilities.getMaintenanceSchedules).mockResolvedValue([schedule]);
    vi.mocked(facilities.getOneIssues).mockResolvedValue([anIssue({ maintenanceScheduleId: schedule.id })]);
    vi.spyOn(facilities, 'createMaintenanceSchedule').mockResolvedValue(schedule);
    vi.spyOn(facilities, 'pauseMaintenanceSchedule').mockResolvedValue(undefined);
    vi.spyOn(facilities, 'deleteMaintenanceSchedule').mockResolvedValue(undefined);

    const component = await open();
    expect(page()).toContain('Inspect boiler');
    expect(page()).toContain('Planned maintenance');
    expect(page()).toContain('Active');

    component.schedulePayload = payload;
    component.scheduleFrequency = 3;
    await component.createSchedule();
    expect(facilities.createMaintenanceSchedule).toHaveBeenCalledWith('f1', payload);

    vi.mocked(facilities.getMaintenanceSchedules).mockResolvedValue([{ ...schedule, isPaused: true }]);
    await component.manageSchedule(schedule, 'pause');
    harness.detectChanges();
    expect(facilities.pauseMaintenanceSchedule).toHaveBeenCalledWith('f1', 's1', true);
    expect(page()).toContain('Paused');

    vi.mocked(facilities.getMaintenanceSchedules).mockResolvedValue([]);
    await component.manageSchedule(schedule, 'delete');
    harness.detectChanges();
    expect(facilities.deleteMaintenanceSchedule).toHaveBeenCalledWith('f1', 's1');
    expect(page()).toContain('No maintenance schedules yet.');
  });

  it('hides maintenance schedule management from tenants', async () => {
    await open({ isManager: false, isTenant: true });
    expect(facilities.getMaintenanceSchedules).not.toHaveBeenCalled();
    expect(page()).not.toContain('Maintenance schedules');
  });

  it('totals actual repair costs by currency from visible issues', async () => {
    vi.mocked(facilities.getOneIssues).mockResolvedValue([
      anIssue({ actualCost: 100, costCurrency: 'NGN' }),
      anIssue({ actualCost: 50, costCurrency: 'NGN' }),
      anIssue({ actualCost: 10, costCurrency: 'GBP' }),
      anIssue({ estimatedCost: 200, costCurrency: 'NGN' })
    ]);
    const component = await open();
    expect(component.maintenanceSpend).toEqual([
      { currency: 'NGN', total: 150 },
      { currency: 'GBP', total: 10 }
    ]);
    expect(page()).toContain('150.00');
  });

  it('stops loading when the facility cannot be found', async () => {
    vi.spyOn(facilities, 'getOne').mockRejectedValue('Not found');
    const fixture = TestBed.createComponent(FacilityDetailsComponent);

    await fixture.componentInstance.ngOnInit();

    expect(fixture.componentInstance.isLoading).toBe(false);
    expect(fixture.componentInstance.loadError).toBe('Not found');
  });

  it('centres the map on the facility, with latitude first', async () => {
    const component = await open();

    expect(component.getMapOptions(facility).center).toEqual(new Leaflet.LatLng(7.2, 5.55));
  });

  it('displays invitation history and refreshes after a resend', async () => {
    const invitations = TestBed.inject(InvitationsService);
    const pending = {
      id: 'invite1', type: 'FacilityOwner' as const, emailAddress: 'owner@example.com',
      invitedBy: 'Mary Manager', expiresAt: '2027-01-01T00:00:00Z', status: 'Pending' as const
    };
    vi.mocked(invitations.list).mockResolvedValue([pending, { ...pending, id: 'invite2', status: 'Revoked' }]);
    vi.spyOn(invitations, 'resend').mockResolvedValue(undefined);
    const component = await open();
    expect(page()).toContain('owner@example.com');
    expect(page()).toContain('Revoked');
    expect(buttonTexts(harness.fixture).filter(text => text === 'Resend')).toHaveLength(1);
    await component.manageInvitation(pending, 'resend');
    expect(invitations.resend).toHaveBeenCalledWith('f1', 'invite1');
    expect(invitations.list).toHaveBeenCalledTimes(2);
  });

  describe('actions offered', () => {
    it('lets the tenant report an issue but not upload documents', async () => {
      await open({ isTenant: true, tenant: { name: 'Ada', emailAddress: 'ada@example.com' } });

      expect(buttonTexts(harness.fixture)).toContain('Report issue');
      expect(buttonTexts(harness.fixture)).not.toContain('Upload document');
    });

    it('lets an owner or manager upload documents and report an issue', async () => {
      await open();

      expect(buttonTexts(harness.fixture)).toContain('Upload document');
      expect(buttonTexts(harness.fixture)).toContain('Report issue');
    });

    it('offers to add tenant details when the facility has no tenant', async () => {
      await open();

      expect(buttonTexts(harness.fixture)).toContain('Add tenant details');
    });

    it('keeps owner and manager actions from the tenant', async () => {
      await open({ isTenant: true, isManager: false, tenant: { name: 'Ada', emailAddress: 'ada@example.com' } });

      expect(buttonTexts(harness.fixture)).not.toContain('Edit facility');
      expect(buttonTexts(harness.fixture)).not.toContain('Archive facility');
      expect(page()).not.toContain('Owners and managers');
    });

    it('lets a manager edit the facility but not archive it', async () => {
      await open();

      expect(buttonTexts(harness.fixture)).toContain('Edit facility');
      expect(buttonTexts(harness.fixture)).not.toContain('Archive facility');
    });

    it('lets an owner archive the facility', async () => {
      await open({ isOwner: true, isManager: false });

      expect(buttonTexts(harness.fixture)).toContain('Archive facility');
    });

    it('shows the tenant instead when there is one', async () => {
      await open({ tenant: { name: 'Ada Lovelace', emailAddress: 'ada@example.com' } });

      expect(page()).toContain('Ada Lovelace');
      expect(buttonTexts(harness.fixture)).not.toContain('Add tenant details');
    });
  });

  describe('tenancy lifecycle', () => {
    const tenant = {
      name: 'Ada Lovelace',
      startsAt: '2025-01-01',
      endsAt: '2025-12-31',
      periods: [{
        periodStart: '2025-01-01',
        periodEnd: '2025-12-31',
        rentAmount: 100000,
        currency: 'NGN',
        duePattern: 'Monthly',
        payments: [{ date: '2025-01-01', amount: 20000 }]
      }]
    };

    it('shows the current rent status and management actions to a manager', async () => {
      await open({ tenant });

      expect(page()).toContain('Partially paid');
      expect(page()).toContain('NGN');
      expect(buttonTexts(harness.fixture)).toContain('Renew tenancy');
      expect(buttonTexts(harness.fixture)).toContain('Record rent payment');
      expect(buttonTexts(harness.fixture)).toContain('End tenancy');
    });

    it('hides tenancy actions from a tenant', async () => {
      await open({ isManager: false, isTenant: true, tenant: { name: 'Ada Lovelace' } });

      expect(buttonTexts(harness.fixture)).not.toContain('Renew tenancy');
      expect(buttonTexts(harness.fixture)).not.toContain('Set rent terms');
      expect(buttonTexts(harness.fixture)).not.toContain('End tenancy');
    });

    it('saves a payment and renders the returned tenancy balance', async () => {
      const updated = {
        ...tenant,
        periods: [{ ...tenant.periods[0], payments: [{ date: '2025-01-01', amount: 100000 }] }]
      };
      const record = vi.spyOn(facilities, 'recordRentPayment')
        .mockResolvedValue({ ...facility, tenant: updated });
      const component = await open({ tenant });
      component.showTenancyModal('payment');
      component.paymentPayload = { date: '2025-01-01', amount: 80000 };

      await component.saveTenancy();
      harness.detectChanges();

      expect(record).toHaveBeenCalledWith('f1', { date: '2025-01-01', amount: 80000 });
      expect(page()).toContain('Paid in full');
      expect(component.isTenancyModalVisible).toBe(false);
    });

    it('ends a tenancy after confirmation and shows its history', async () => {
      const end = vi.spyOn(facilities, 'endTenancy')
        .mockResolvedValue({ ...facility, previousTenancies: [tenant] });
      const component = await open({ tenant });
      component.showTenancyModal('end');

      expect(end).not.toHaveBeenCalled();
      await component.saveTenancy();
      harness.detectChanges();

      expect(end).toHaveBeenCalledWith('f1');
      expect(page()).toContain('Ended tenancies');
      expect(buttonTexts(harness.fixture)).toContain('Add tenant details');
    });
  });

  it('opens an issue from its code link', async () => {
    await open();

    (harness.routeNativeElement!.querySelector('a.fh-code-link') as HTMLElement).click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/dashboard/issues/i1');
  });
  describe('documents', () => {
    it('adds an uploaded document once the upload finishes', async () => {
      const events = new Subject<any>();
      const upload = vi.spyOn(facilities, 'uploadDocument').mockReturnValue(events);
      const component = await open();
      component.showDocumentModal();
      const file = new File([ 'x' ], 'lease.pdf');
      component.documentSelected({ target: { files: [ file ] } });

      component.uploadDocument();
      expect(upload).toHaveBeenCalledWith('f1', { file });
      expect(component.documents).toHaveLength(2);

      events.next(new HttpResponse({ body: aDocument('d3') }));

      expect(component.documents.map(d => d.id)).toEqual([ 'd3', 'd1', 'd2' ]);
      expect(component.isNewDocModalVisible).toBe(false);
      expect(component.isUploadingDoc).toBe(false);
    });

    it('shows the error when an upload fails', async () => {
      const events = new Subject<any>();
      vi.spyOn(facilities, 'uploadDocument').mockReturnValue(events);
      const component = await open();

      component.uploadDocument();
      events.error('File type not allowed');

      expect(component.errorMessage).toBe('File type not allowed');
      expect(component.isUploadingDoc).toBe(false);
    });

    it('downloads a document under its ID and file name', async () => {
      const download = vi.spyOn(TestBed.inject(FileDownloadService), 'downloadFile').mockImplementation(() => {});
      const component = await open();

      await component.downloadFile(aDocument('d1'));

      expect(download).toHaveBeenCalledWith('https://files.example.com/d1.pdf', 'd1-d1.pdf');
    });

    it('asks before deleting a document and deletes it once confirmed', async () => {
      vi.spyOn(facilities, 'deleteDocument').mockResolvedValue({ message: 'Document deleted' });
      const component = await open();

      component.showDeleteModal(aDocument('d2'));
      expect(component.isDeleteModalVisible).toBe(true);
      expect(facilities.deleteDocument).not.toHaveBeenCalled();

      await component.deleteSelectedDocument();

      expect(facilities.deleteDocument).toHaveBeenCalledWith('f1', 'd2');
      expect(component.documents.map(d => d.id)).toEqual([ 'd1' ]);
      expect(component.isDeleteModalVisible).toBe(false);
    });

    it('keeps the document when deleting is cancelled', async () => {
      vi.spyOn(facilities, 'deleteDocument');
      const component = await open();

      component.showDeleteModal(aDocument('d2'));
      component.dismissDeleteModal();

      expect(facilities.deleteDocument).not.toHaveBeenCalled();
      expect(component.documents).toHaveLength(2);
    });

    it('removes a deleted document', async () => {
      vi.spyOn(facilities, 'deleteDocument').mockResolvedValue({ message: 'Document deleted' });
      const component = await open();

      await component.deleteDocument(aDocument('d2'));

      expect(facilities.deleteDocument).toHaveBeenCalledWith('f1', 'd2');
      expect(component.documents.map(d => d.id)).toEqual([ 'd1' ]);
    });

    it('leaves the other documents alone when the same document is deleted twice', async () => {
      vi.spyOn(facilities, 'deleteDocument').mockResolvedValue({ message: 'Document deleted' });
      const component = await open();

      await Promise.all([ component.deleteDocument(aDocument('d1')), component.deleteDocument(aDocument('d1')) ]);

      expect(component.documents.map(d => d.id)).toEqual([ 'd2' ]);
    });

    it('keeps the document and shows the error when deleting fails', async () => {
      vi.spyOn(facilities, 'deleteDocument').mockRejectedValue('Not allowed');
      const showError = vi.spyOn(TestBed.inject(NotificationService), 'showError');
      const component = await open();

      await component.deleteDocument(aDocument('d2'));

      expect(component.documents).toHaveLength(2);
      expect(showError).toHaveBeenCalledWith('Not allowed');
    });
  });

  describe('archiving', () => {
    it('archives the facility once confirmed and returns to the list', async () => {
      vi.spyOn(facilities, 'archive').mockResolvedValue({ message: 'Archived' });
      const component = await open({ isOwner: true });

      component.showArchiveModal();
      await component.archiveFacility();

      expect(facilities.archive).toHaveBeenCalledWith('f1');
      expect(component.isArchiveModalVisible).toBe(false);
      expect(TestBed.inject(Router).url).toBe('/dashboard/facilities');
    });
  });

  describe('inviting a tenant', () => {
    it('shows the invited tenant and closes the form', async () => {
      const tenant = { name: 'Ada Lovelace', emailAddress: 'ada@example.com' };
      const invite = vi.spyOn(TestBed.inject(InvitationsService), 'inviteTenant').mockResolvedValue(tenant);
      const component = await open();
      component.showNewTenantModal();
      component.newTenantPayload = { name: 'Ada Lovelace', emailAddress: 'ada@example.com' };

      await component.inviteTenant();
      harness.detectChanges();

      expect(invite).toHaveBeenCalledWith('f1', { name: 'Ada Lovelace', emailAddress: 'ada@example.com' });
      expect(page()).toContain('Ada Lovelace');
      expect(component.isNewTenantModalVisible).toBe(false);
    });

    it('keeps the form open with the error when the invitation fails', async () => {
      vi.spyOn(TestBed.inject(InvitationsService), 'inviteTenant').mockRejectedValue('Facility already has a tenant');
      const component = await open();
      component.showNewTenantModal();

      await component.inviteTenant();

      expect(component.errorMessage).toBe('Facility already has a tenant');
      expect(component.isNewTenantModalVisible).toBe(true);
      expect(component.isCreatingTenant).toBe(false);
    });
  });

  describe('reporting an issue', () => {
    it('adds the reported issue to the top of the list', async () => {
      const report = vi.spyOn(TestBed.inject(IssuesService), 'report').mockResolvedValue(anIssue({ id: 'i2' }));
      const component = await open({ isTenant: true });
      component.showNewIssueModal();
      component.newIssuePayload = { description: 'Leaking tap' };

      await component.reportIssue();

      expect(report).toHaveBeenCalledWith('f1', { description: 'Leaking tap' });
      expect(component.issues.map(i => i.id)).toEqual([ 'i2', 'i1' ]);
      expect(component.isReportModalVisible).toBe(false);
    });

    it('keeps the form open with the error when reporting fails', async () => {
      vi.spyOn(TestBed.inject(IssuesService), 'report').mockRejectedValue('Description is required');
      const component = await open({ isTenant: true });
      component.showNewIssueModal();

      await component.reportIssue();

      expect(component.errorMessage).toBe('Description is required');
      expect(component.isReportModalVisible).toBe(true);
      expect(component.isFilingReport).toBe(false);
    });
  });
});
