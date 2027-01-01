import { Inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { asPromise, toHttpParams } from '../utils';
import { Observable } from 'rxjs';
import { CreateFacilityUnitPayload, MaintenanceSchedule, MaintenanceSchedulePayload, FacilityListQuery, FacilityPortfolioEntry, FacilitySummary, PagedRes, RenewTenancyPayload, RentPaymentPayload, SetRentPayload } from '../models';

@Injectable({
  providedIn: 'root'
})
export class FacilitiesService {
  private readonly apiBaseUrl;

  constructor(private http: HttpClient, @Inject('BASE_URL') baseUrl: string) {
    this.apiBaseUrl = `${baseUrl}api/facilities`;
  }

  getAll(query: FacilityListQuery = {}): Promise<PagedRes<FacilitySummary>> {
    return asPromise(this.http.get<PagedRes<FacilitySummary>>(this.apiBaseUrl, {
      params: toHttpParams({
        page: query.page,
        pageSize: query.pageSize,
        search: query.search,
        role: query.role
      })
    }));
  }

  getOne(facilityId: string): Promise<any> {
    return asPromise(this.http.get<any>(`${this.apiBaseUrl}/${facilityId}`));
  }

  getPortfolio(): Promise<FacilityPortfolioEntry[]> {
    return asPromise(this.http.get<FacilityPortfolioEntry[]>(`${this.apiBaseUrl}/portfolio`));
  }

  getOneDocuments(facilityId: string): Promise<any[]> {
    return asPromise(this.http.get<any>(`${this.apiBaseUrl}/${facilityId}/documents`));
  }

  uploadDocument(facilityId: string, payload: any): Observable<any> {
    const formData = new FormData();
    formData.append('type', payload.type);
    formData.append('file', payload.file);

    return this.http.post<any>(`${this.apiBaseUrl}/${facilityId}/documents`, formData, {
      reportProgress: true,
      observe: 'events',
      responseType: 'json'
    });
  }

  deleteDocument(facilityId: string, documentId: string): Promise<any> {
    return asPromise(this.http.delete<any>(`${this.apiBaseUrl}/${facilityId}/documents/${documentId}`));
  }

  getOneIssues(facilityId: string): Promise<any[]> {
    return asPromise(this.http.get<any>(`${this.apiBaseUrl}/${facilityId}/issues`));
  }

  createUnit(facilityId: string, payload: CreateFacilityUnitPayload): Promise<any> {
    return asPromise(this.http.post<any>(`${this.apiBaseUrl}/${facilityId}/units`, payload));
  }

  getMaintenanceSchedules(facilityId: string): Promise<MaintenanceSchedule[]> {
    return asPromise(this.http.get<MaintenanceSchedule[]>(`${this.apiBaseUrl}/${facilityId}/maintenance-schedules`));
  }

  createMaintenanceSchedule(facilityId: string, payload: MaintenanceSchedulePayload): Promise<MaintenanceSchedule> {
    return asPromise(this.http.post<MaintenanceSchedule>(`${this.apiBaseUrl}/${facilityId}/maintenance-schedules`, payload));
  }

  pauseMaintenanceSchedule(facilityId: string, id: string, isPaused: boolean): Promise<void> {
    return asPromise(this.http.patch<void>(`${this.apiBaseUrl}/${facilityId}/maintenance-schedules/${id}`, { isPaused }));
  }

  deleteMaintenanceSchedule(facilityId: string, id: string): Promise<void> {
    return asPromise(this.http.delete<void>(`${this.apiBaseUrl}/${facilityId}/maintenance-schedules/${id}`));
  }

  create(payload: any): Promise<any> {
    return asPromise(this.http.post<any>(this.apiBaseUrl, payload));
  }

  update(facilityId: string, payload: any): Promise<any> {
    return asPromise(this.http.put<any>(`${this.apiBaseUrl}/${facilityId}`, payload));
  }

  archive(facilityId: string): Promise<any> {
    return asPromise(this.http.post<any>(`${this.apiBaseUrl}/${facilityId}/archive`, {}));
  }

  renewTenancy(facilityId: string, payload: RenewTenancyPayload): Promise<any> {
    return asPromise(this.http.post<any>(`${this.apiBaseUrl}/${facilityId}/tenancy/renew`, payload));
  }

  setRent(facilityId: string, payload: SetRentPayload): Promise<any> {
    return asPromise(this.http.put<any>(`${this.apiBaseUrl}/${facilityId}/tenancy/rent`, payload));
  }

  recordRentPayment(facilityId: string, payload: RentPaymentPayload): Promise<any> {
    return asPromise(this.http.post<any>(`${this.apiBaseUrl}/${facilityId}/tenancy/payments`, payload));
  }

  endTenancy(facilityId: string): Promise<any> {
    return asPromise(this.http.delete<any>(`${this.apiBaseUrl}/${facilityId}/tenancy`));
  }

  removeManager(facilityId: string, managerId: string): Promise<any> {
    return asPromise(this.http.delete<any>(`${this.apiBaseUrl}/${facilityId}/managers/${managerId}`));
  }

  removeOwner(facilityId: string, ownerId: string): Promise<any> {
    return asPromise(this.http.delete<any>(`${this.apiBaseUrl}/${facilityId}/owners/${ownerId}`));
  }

  demoteOwner(facilityId: string, ownerId: string): Promise<any> {
    return asPromise(this.http.post<any>(`${this.apiBaseUrl}/${facilityId}/owners/${ownerId}/demote`, {}));
  }
}
