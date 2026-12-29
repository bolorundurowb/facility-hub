import { Inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { asPromise } from '../utils';

export interface FacilityInvitation {
  id: string;
  type: 'FacilityOwner' | 'FacilityManager' | 'FacilityTenant';
  emailAddress: string;
  invitedBy: string;
  expiresAt: string;
  status: 'Pending' | 'Claimed' | 'Expired' | 'Revoked';
}

@Injectable({
  providedIn: 'root'
})
export class InvitationsService {
  private readonly apiBaseUrl;

  constructor(private http: HttpClient, @Inject('BASE_URL') baseUrl: string) {
    this.apiBaseUrl = `${baseUrl}api/invitations`;
  }

  list(facilityId: string): Promise<FacilityInvitation[]> {
    return asPromise(this.http.get<FacilityInvitation[]>(this.apiBaseUrl + '/facility/' + facilityId));
  }

  resend(facilityId: string, invitationId: string): Promise<void> {
    return asPromise(this.http.post<void>(this.apiBaseUrl + '/facility/' + facilityId + '/' + invitationId + '/resend', {}));
  }

  revoke(facilityId: string, invitationId: string): Promise<void> {
    return asPromise(this.http.post<void>(this.apiBaseUrl + '/facility/' + facilityId + '/' + invitationId + '/revoke', {}));
  }

  inviteTenant(facilityId: string, payload: any): Promise<any> {
    payload.facilityId = facilityId;
    return asPromise(this.http.post<any>(`${this.apiBaseUrl}/tenant`, payload));
  }
}
