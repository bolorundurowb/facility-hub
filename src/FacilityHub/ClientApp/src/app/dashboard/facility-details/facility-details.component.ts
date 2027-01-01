import { Component, OnInit, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { skip } from 'rxjs';
import {
  FacilitiesService,
  FileDownloadService,
  InvitationsService,
  IssuesService,
  NotificationService
} from '../../services';
import { ActivatedRoute, Router } from '@angular/router';
import * as Leaflet from 'leaflet';
import {
  createMarker,
  getLayers,
  getUserDisplayName,
  mapDocumentTypeToText,
  mapIssueCategoryToText,
  mapIssueStatusToBadgeClass,
  mapIssueStatusToText,
  createMarkerIcon,
  styleMap,
} from '../../utils';
import {
  CreateFacilityUnitPayload, FacilityUnit,
  DocumentRes, DocumentType, IssueCategory, IssuePriority, IssueRes, LocationRes,
  MaintenanceSchedule, MaintenanceSchedulePayload, RenewTenancyPayload, RentDuePattern, RentPaymentPayload, SetRentPayload, TenancyPeriodRes, TenantRes
} from '../../models';
import { HttpEventType } from '@angular/common/http';
import { FacilityInvitation } from '../../services/invitations.service';

interface FacilityPersonDto {
  id: string;
  firstName?: string;
  lastName?: string;
  emailAddress: string;
}

interface FacilityDetailsDto {
  id: string;
  name: string;
  address: string;
  isTenant: boolean;
  isOwner: boolean;
  isManager: boolean;
  isArchived: boolean;
  parentId?: string;
  parentName?: string;
  canViewParent?: boolean;
  isBuilding?: boolean;
  units?: FacilityUnit[];
  inheritedOwners?: FacilityPersonDto[];
  inheritedManagers?: FacilityPersonDto[];
  location?: LocationRes;
  tenant?: TenantRes;
  previousTenancies?: TenantRes[];
  owners: FacilityPersonDto[];
  managers: FacilityPersonDto[];
}

interface FacilityEditPayload {
  name?: string;
  address?: string;
  location?: {
    longitude?: number;
    latitude?: number;
  };
}

interface FacilityDocumentUploadPayload {
  type?: DocumentType,
  file?: any;
}

interface FacilityTenantPayload {
  name?: string;
  emailAddress?: string;
  phoneNumber?: string;
  startsAt?: Date;
  endsAt?: Date;
  paidAt?: Date;
}

type TenancyAction = 'renew' | 'rent' | 'payment' | 'end';

interface FacilityIssuePayload {
  facilityId?: string;
  occurredAt?: Date;
  description?: string;
  location?: string;
  remedialAction?: string;
  priority?: IssuePriority;
  category?: IssueCategory;
}

@Component({
    selector: 'fh-dashboard-facility-details',
    templateUrl: './facility-details.component.html',
    styleUrl: './facility-details.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class FacilityDetailsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  isLoading = true;
  showUnitForm = false;
  isCreatingUnit = false;
  unitPayload: CreateFacilityUnitPayload = { name: '' };

  get canAddUnit() {
    return this.canAdminister && !this.facility?.parentId && !this.facility?.tenant;
  }

  get unitOpenIssues() {
    return this.facility?.units?.filter(unit => !unit.isArchived)
      .reduce((total, unit) => total + unit.openIssueCount, 0) ?? 0;
  }

  async createUnit() {
    this.isCreatingUnit = true;
    try {
      await this.facilityService.createUnit(this.facilityId!, this.unitPayload);
      this.unitPayload = { name: '' };
      this.showUnitForm = false;
      await this.load();
      this.notificationService.showSuccess('Unit created successfully');
    } catch (e) {
      this.notificationService.showError(e as string);
    } finally {
      this.isCreatingUnit = false;
    }
  }
  loadError: string | undefined;

  facilityId?: string;
  facility?: FacilityDetailsDto;
  documents: Array<DocumentRes> = [];
  issues: Array<IssueRes> = [];
  invitations: FacilityInvitation[] = [];
  invitationError?: string;
  schedules: MaintenanceSchedule[] = [];
  scheduleError?: string;
  isManagingSchedule = false;
  showScheduleForm = false;
  scheduleToDelete?: MaintenanceSchedule;
  scheduleFrequency = 1;
  schedulePayload: MaintenanceSchedulePayload = this.emptySchedule();

  private emptySchedule(): MaintenanceSchedulePayload {
    return { taskName: '', category: IssueCategory.OTHER, priority: IssuePriority.MEDIUM, intervalMonths: 1, startDate: '' };
  }

  async loadSchedules() {
    this.schedules = [];
    this.scheduleError = undefined;
    if (!this.canAdminister) {
      return;
    }
    try {
      this.schedules = await this.facilityService.getMaintenanceSchedules(this.facilityId!);
    } catch (e) {
      this.scheduleError = typeof e === 'string' ? e : 'Maintenance schedules could not be loaded.';
    }
  }

  async createSchedule() {
    this.isManagingSchedule = true;
    try {
      const payload = { ...this.schedulePayload, intervalMonths: this.scheduleFrequency || this.schedulePayload.intervalMonths };
      await this.facilityService.createMaintenanceSchedule(this.facilityId!, payload);
      this.showScheduleForm = false;
      this.schedulePayload = this.emptySchedule();
      this.scheduleFrequency = 1;
      await this.loadSchedules();
      this.notificationService.showSuccess('Maintenance schedule created');
    } catch (e) {
      this.notificationService.showError(e as string);
    } finally {
      this.isManagingSchedule = false;
    }
  }

  async manageSchedule(schedule: MaintenanceSchedule, action: 'pause' | 'delete') {
    this.isManagingSchedule = true;
    try {
      if (action === 'delete') {
        await this.facilityService.deleteMaintenanceSchedule(this.facilityId!, schedule.id);
      } else {
        await this.facilityService.pauseMaintenanceSchedule(this.facilityId!, schedule.id, !schedule.isPaused);
      }
      this.scheduleToDelete = undefined;
      await this.loadSchedules();
      this.notificationService.showSuccess('Maintenance schedule updated');
    } catch (e) {
      this.notificationService.showError(e as string);
    } finally {
      this.isManagingSchedule = false;
    }
  }
  isLoadingInvitations = false;
  isManagingInvitation = false;
  invitationToRevoke?: FacilityInvitation;

  get maintenanceSpend(): { currency: string; total: number }[] {
    const totals = new Map<string, number>();
    for (const issue of this.issues) {
      if (issue.actualCost != null && issue.costCurrency) {
        totals.set(issue.costCurrency, (totals.get(issue.costCurrency) ?? 0) + issue.actualCost);
      }
    }
    return Array.from(totals, ([currency, total]) => ({ currency, total }));
  }

  hasError = false;
  errorMessage?: string;

  isNewDocModalVisible = false;
  isUploadingDoc = false;
  newDocPayload: FacilityDocumentUploadPayload = {};

  isNewTenantModalVisible = false;
  isCreatingTenant = false;
  newTenantPayload: FacilityTenantPayload = {};

  isTenancyModalVisible = false;
  isSavingTenancy = false;
  tenancyAction: TenancyAction = 'renew';
  renewalPayload: RenewTenancyPayload = {};
  rentPayload: SetRentPayload = { duePattern: 'Upfront' };
  paymentPayload: RentPaymentPayload = {};
  readonly duePatterns: RentDuePattern[] = ['Upfront', 'Monthly', 'Quarterly', 'Annually'];

  isReportModalVisible = false;
  isFilingReport = false;
  newIssuePayload: FacilityIssuePayload = {};

  isEditModalVisible = false;
  isSavingFacility = false;
  editPayload: FacilityEditPayload = {};
  editMapLayers: Leaflet.Layer[] = [];

  isArchiveModalVisible = false;
  isArchiving = false;

  isDeleteModalVisible = false;
  documentToDelete?: DocumentRes;

  constructor(title: Title, private facilityService: FacilitiesService, private route: ActivatedRoute,
              private notificationService: NotificationService,
              private downloadService: FileDownloadService, private invitationService: InvitationsService,
              private issueService: IssuesService, private router: Router) {
    title.setTitle('Facility details | Facility Hub');
  }

  protected readonly mapDocumentTypeToText = mapDocumentTypeToText;
  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;
  protected readonly mapIssueCategoryToText = mapIssueCategoryToText;
  protected readonly issuePriorities = Object.values(IssuePriority);
  protected readonly issueCategories = Object.values(IssueCategory);

  async ngOnInit() {
    this.route.params.pipe(skip(1), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.showUnitForm = false;
      this.unitPayload = { name: '' };
      void this.load();
    });
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      const facilityId = this.route.snapshot.params['facilityId'];

      this.facility = await this.facilityService.getOne(facilityId);
      this.documents = await this.facilityService.getOneDocuments(facilityId);
      this.issues = await this.facilityService.getOneIssues(facilityId);

      this.facilityId = facilityId;
      await this.loadInvitations();
      await this.loadSchedules();
    } catch (e: any) {
      this.facility = undefined;
      this.loadError = typeof e === 'string' ? e : 'The facility could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  async loadInvitations() {
    this.invitations = [];
    this.invitationError = undefined;
    if (!this.facility?.isOwner && !this.facility?.isManager) {
      return;
    }
    this.isLoadingInvitations = true;
    try {
      this.invitations = await this.invitationService.list(this.facilityId!);
    } catch (e) {
      this.invitationError = typeof e === 'string' ? e : 'Invitations could not be loaded.';
    } finally {
      this.isLoadingInvitations = false;
    }
  }

  invitationRole(invitation: FacilityInvitation) {
    return { FacilityOwner: 'Owner', FacilityManager: 'Manager', FacilityTenant: 'Tenant' }[invitation.type];
  }

  async manageInvitation(invitation: FacilityInvitation, action: 'resend' | 'revoke') {
    this.isManagingInvitation = true;
    try {
      await this.invitationService[action](this.facilityId!, invitation.id);
      this.notificationService.showSuccess(action === 'resend' ? 'Invitation resent' : 'Invitation revoked');
    } catch (e) {
      this.notificationService.showError(e as string);
    } finally {
      this.invitationToRevoke = undefined;
      await this.loadInvitations();
      this.isManagingInvitation = false;
    }
  }

  get canAdminister() {
    return !!this.facility && !this.facility.isArchived && (this.facility.isOwner || this.facility.isManager);
  }

  get canChangeOwners() {
    return !!this.facility && !this.facility.isArchived && this.facility.isOwner;
  }

  personName(person: FacilityPersonDto) {
    return getUserDisplayName(person);
  }

  initials(name?: string) {
    const words = (name ?? '').trim().split(/[\s@.]+/).filter(Boolean);
    return words.slice(0, 2).map(word => word[0]).join('').toUpperCase();
  }

  showEditModal() {
    if (!this.facility) {
      return;
    }

    this.editPayload = {
      name: this.facility.name,
      address: this.facility.address,
      location: this.facility.location
        ? { longitude: this.facility.location.longitude, latitude: this.facility.location.latitude }
        : undefined
    };
    this.editMapLayers = getLayers();
    if (this.facility.location) {
      this.editMapLayers = [ ...this.editMapLayers, this.createMarker(this.facility.location.latitude, this.facility.location.longitude) ];
    }
    this.hasError = false;
    this.isEditModalVisible = true;
  }

  dismissEditModal() {
    if (this.isSavingFacility) {
      return;
    }

    this.isEditModalVisible = false;
    this.editPayload = {};
  }

  async saveFacility() {
    this.isSavingFacility = true;
    this.hasError = false;

    try {
      this.facility = await this.facilityService.update(this.facilityId!, this.editPayload);
      this.isEditModalVisible = false;
      this.editPayload = {};
      this.notificationService.showSuccess('Facility successfully updated');
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isSavingFacility = false;
    }
  }

  getEditMapOptions(): Leaflet.MapOptions {
    const latitude = this.editPayload.location?.latitude ?? 7.2008237;
    const longitude = this.editPayload.location?.longitude ?? 5.5532686;

    return {
      maxZoom: 18,
      minZoom: 3,
      zoom: 15,
      center: new Leaflet.LatLng(latitude, longitude)
    };
  }

  editMapClicked(event: any) {
    const marker = this.createMarker(event.latlng.lat, event.latlng.lng);
    this.editMapLayers = [ ...getLayers(), marker ];
  }

  showArchiveModal() {
    this.isArchiveModalVisible = true;
  }

  dismissArchiveModal() {
    if (!this.isArchiving) {
      this.isArchiveModalVisible = false;
    }
  }

  async archiveFacility() {
    this.isArchiving = true;

    try {
      await this.facilityService.archive(this.facilityId!);
      this.isArchiveModalVisible = false;
      this.notificationService.showSuccess('Facility archived successfully');
      await this.router.navigate([ 'dashboard', 'facilities' ]);
    } catch (e) {
      this.notificationService.showError(e as string);
    } finally {
      this.isArchiving = false;
    }
  }

  async removeManager(person: FacilityPersonDto) {
    try {
      const response = await this.facilityService.removeManager(this.facilityId!, person.id);
      this.notificationService.showSuccess(response.message);
      await this.reloadFacilityOrLeave();
    } catch (e) {
      this.notificationService.showError(e as string);
    }
  }

  async removeOwner(person: FacilityPersonDto) {
    try {
      const response = await this.facilityService.removeOwner(this.facilityId!, person.id);
      this.notificationService.showSuccess(response.message);
      await this.reloadFacilityOrLeave();
    } catch (e) {
      this.notificationService.showError(e as string);
    }
  }

  async demoteOwner(person: FacilityPersonDto) {
    try {
      this.facility = await this.facilityService.demoteOwner(this.facilityId!, person.id);
      this.notificationService.showSuccess('Owner demoted to manager');
    } catch (e) {
      this.notificationService.showError(e as string);
    }
  }

  private async reloadFacilityOrLeave() {
    try {
      this.facility = await this.facilityService.getOne(this.facilityId!);
    } catch {
      await this.router.navigate([ 'dashboard', 'facilities' ]);
    }
  }

  private createMarker(latitude: number, longitude: number) {
    const marker = new Leaflet.Marker(
      new Leaflet.LatLng(latitude, longitude),
      {
        draggable: true,
        icon: createMarkerIcon()
      });
    marker.on('dragend', (dragEvent) => {
      const latLng: Leaflet.LatLng = dragEvent.target._latlng;
      this.editPayload.location = {
        longitude: latLng.lng,
        latitude: latLng.lat
      };
    });
    this.editPayload.location = { longitude, latitude };
    return marker;
  }

  showDocumentModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.newDocPayload = {};
    this.isNewDocModalVisible = true;
  }

  uploadDocument() {
    this.isUploadingDoc = true;
    this.hasError = false;

    this.facilityService.uploadDocument(this.facilityId!, this.newDocPayload)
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

  dismissDocumentModal() {
    this.isNewDocModalVisible = false;
    this.newDocPayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  documentSelected(event: any) {
    this.newDocPayload.file = event.target.files[0];
  }

  getMapOptions(facility: any): Leaflet.MapOptions {
    return {
      layers: [
        ...getLayers(),
        createMarker(facility.location.latitude, facility.location.longitude)
      ],
      minZoom: 10,
      maxZoom: 18,
      zoom: 17,
      center: new Leaflet.LatLng(facility.location.latitude, facility.location.longitude)
    };
  }

  onMapReady(map: Leaflet.Map) {
    styleMap(map);
    if (!this.facility?.location) {
      return;
    }

    setTimeout(() => {
      if (!map.getContainer()?.isConnected || !this.facility?.location) {
        return;
      }

      map.invalidateSize();
      map.setView([ this.facility.location.latitude, this.facility.location.longitude ], 17);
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
      const response = await this.facilityService.deleteDocument(this.facilityId!, document.id);

      this.documents = this.documents.filter(doc => doc.id !== document.id);

      this.notificationService.showSuccess(response.message);
    } catch (e) {
      this.notificationService.showError(e as string);
    }
  }

  get currentPeriod(): TenancyPeriodRes | undefined {
    return this.facility?.tenant?.periods?.[0];
  }

  get tenancyActionTitle() {
    return {
      renew: 'Renew tenancy',
      rent: 'Set rent terms',
      payment: 'Record rent payment',
      end: 'End tenancy'
    }[this.tenancyAction];
  }

  totalPaid(period: TenancyPeriodRes) {
    return period.payments.reduce((total, payment) => total + payment.amount, 0);
  }

  paymentStatus(period: TenancyPeriodRes) {
    if (period.rentAmount == null) {
      return 'Rent terms not recorded';
    }
    if (!period.payments.length && period.paidAt) {
      return 'Legacy payment amount not recorded';
    }
    const paid = this.totalPaid(period);
    if (paid >= period.rentAmount) {
      return 'Paid in full';
    }
    return paid > 0 ? 'Partially paid' : 'Unpaid';
  }

  showTenancyModal(action: TenancyAction) {
    this.tenancyAction = action;
    this.hasError = false;
    this.errorMessage = undefined;
    this.renewalPayload = {};
    this.rentPayload = {
      amount: this.currentPeriod?.rentAmount ?? undefined,
      currency: this.currentPeriod?.currency ?? 'NGN',
      duePattern: this.currentPeriod?.duePattern ?? 'Upfront'
    };
    this.paymentPayload = {};
    this.isTenancyModalVisible = true;
  }

  dismissTenancyModal() {
    if (!this.isSavingTenancy) {
      this.isTenancyModalVisible = false;
    }
  }

  async saveTenancy() {
    this.isSavingTenancy = true;
    this.hasError = false;

    try {
      const id = this.facilityId!;
      switch (this.tenancyAction) {
        case 'renew':
          this.facility = await this.facilityService.renewTenancy(id, this.renewalPayload);
          break;
        case 'rent':
          this.facility = await this.facilityService.setRent(id, this.rentPayload);
          break;
        case 'payment':
          this.facility = await this.facilityService.recordRentPayment(id, this.paymentPayload);
          break;
        case 'end':
          this.facility = await this.facilityService.endTenancy(id);
          break;
      }
      this.isTenancyModalVisible = false;
      this.notificationService.showSuccess('Tenancy updated successfully');
      await this.loadInvitations();
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isSavingTenancy = false;
    }
  }

  showNewTenantModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.newTenantPayload = {};
    this.isNewTenantModalVisible = true;
  }

  dismissNewTenantModal() {
    this.isNewTenantModalVisible = false;
    this.newTenantPayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async inviteTenant() {
    this.isCreatingTenant = true;
    this.hasError = false;

    try {
      const response = await this.invitationService.inviteTenant(this.facilityId!, this.newTenantPayload);

      if (this.facility) {
        this.facility.tenant = response;
      }

      this.dismissNewTenantModal();
      this.notificationService.showSuccess('Tenant successfully registered');
      await this.loadInvitations();
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isCreatingTenant = false;
    }
  }

  showNewIssueModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.newIssuePayload = { priority: IssuePriority.MEDIUM };
    this.isReportModalVisible = true;
  }

  dismissNewIssueModal() {
    this.isReportModalVisible = false;
    this.newIssuePayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async reportIssue() {
    this.isFilingReport = true;
    this.hasError = false;

    try {
      const response = await this.issueService.report(this.facilityId!, this.newIssuePayload);
      this.issues.unshift(response);

      this.dismissNewIssueModal();
      this.notificationService.showSuccess('Report successfully filed');
    } catch (e) {
      this.errorMessage = e as string;
      this.hasError = true;
    } finally {
      this.isFilingReport = false;
    }
  }
}
