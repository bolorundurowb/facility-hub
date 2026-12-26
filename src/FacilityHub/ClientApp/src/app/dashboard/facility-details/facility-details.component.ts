import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import {
  FacilitiesService,
  FileDownloadService,
  InvitationsService,
  IssuesService,
  NotificationService
} from '../../services';
import { ActivatedRoute } from '@angular/router';
import * as Leaflet from 'leaflet';
import { createMarker, getLayers, mapDocumentTypeToText, mapIssueStatusToBadgeClass, mapIssueStatusToText } from '../../utils';
import { Location } from '@angular/common';
import { cilArrowLeft, cilCloudDownload, cilCloudUpload, cilNoteAdd, cilTrash, cilUserPlus } from '@coreui/icons';
import { DocumentRes, DocumentType, IssueRes, LocationRes, TenantRes } from '../../models';
import { HttpEventType } from '@angular/common/http';

interface FacilityDetailsDto {
  id: string;
  name: string;
  address: string;
  isTenant: boolean,
  location?: LocationRes,
  tenant?: TenantRes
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

interface FacilityIssuePayload {
  facilityId?: string;
  occurredAt?: Date;
  description?: string;
  location?: string;
  remedialAction?: string;
}

@Component({
    selector: 'fh-dashboard-facility-details',
    templateUrl: './facility-details.component.html',
    styleUrl: './facility-details.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class FacilityDetailsComponent implements OnInit {
  isLoading = true;
  loadError: string | undefined;
  icons = { cilCloudUpload, cilNoteAdd, cilCloudDownload, cilTrash, cilArrowLeft, cilUserPlus };

  facilityId?: string;
  facility?: FacilityDetailsDto;
  documents: Array<DocumentRes> = [];
  issues: Array<IssueRes> = [];

  hasError = false;
  errorMessage?: string;

  isNewDocModalVisible = false;
  isUploadingDoc = false;
  newDocPayload: FacilityDocumentUploadPayload = {};

  isNewTenantModalVisible = false;
  isCreatingTenant = false;
  newTenantPayload: FacilityTenantPayload = {};

  isReportModalVisible = false;
  isFilingReport = false;
  newIssuePayload: FacilityIssuePayload = {};

  constructor(title: Title, private facilityService: FacilitiesService, private route: ActivatedRoute,
              private location: Location, private notificationService: NotificationService,
              private downloadService: FileDownloadService, private invitationService: InvitationsService,
              private issueService: IssuesService) {
    title.setTitle('Facility details | Facility Hub');
  }

  protected readonly mapDocumentTypeToText = mapDocumentTypeToText;
  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;

  async ngOnInit() {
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
    } catch (e: any) {
      this.facility = undefined;
      this.loadError = typeof e === 'string' ? e : 'The facility could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  goBack() {
    this.location.back();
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
    if (!this.facility?.location) {
      return;
    }

    setTimeout(() => {
      map.invalidateSize();
      map.setView([ this.facility!.location!.latitude, this.facility!.location!.longitude ], 17);
    });
  }

  async downloadFile(document: DocumentRes) {
    this.downloadService.downloadFile(
      document.url,
      `${document.id}-${document.fileName}`
    );
  }

  async deleteDocument(document: DocumentRes) {
    try {
      const response = await this.facilityService.deleteDocument(this.facilityId!, document.id);

      const documentIndex = this.documents.findIndex((doc) => {
        return doc.id === document.id;
      });
      this.documents.splice(documentIndex, 1);

      this.notificationService.showSuccess(response.message);
    } catch (e) {
      this.notificationService.showError(e as string);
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
    this.newIssuePayload = {};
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
