import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { InvitationsService } from './invitations.service';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('InvitationsService', () => {
  let service: InvitationsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    service = TestBed.inject(InvitationsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('inviteTenant posts the payload with the facility ID', async () => {
    const payload: any = { name: 'Ada', emailAddress: 'ada@example.com' };

    const promise = service.inviteTenant('f1', payload);
    const req = http.expectOne(`${BASE_URL}api/invitations/tenant`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ name: 'Ada', emailAddress: 'ada@example.com', facilityId: 'f1' });
    req.flush({ message: 'Invited' });

    await expect(promise).resolves.toEqual({ message: 'Invited' });
  });
});
