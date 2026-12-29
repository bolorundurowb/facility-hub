import { TestBed } from '@angular/core/testing';
import { HttpEventType } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
import { FacilitiesService } from './facilities.service';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('FacilitiesService', () => {
  const api = `${BASE_URL}api/facilities`;
  let service: FacilitiesService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    service = TestBed.inject(FacilitiesService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it.each([
    [ 'getAll', () => service.getAll(), api ],
    [ 'getPortfolio', () => service.getPortfolio(), `${api}/portfolio` ],
    [ 'getOne', () => service.getOne('f1'), `${api}/f1` ],
    [ 'getOneDocuments', () => service.getOneDocuments('f1'), `${api}/f1/documents` ],
    [ 'getOneIssues', () => service.getOneIssues('f1'), `${api}/f1/issues` ],
  ])('%s sends a GET to the right URL', async (_, call, url) => {
    const promise = call();
    const req = http.expectOne(url);
    expect(req.request.method).toBe('GET');
    req.flush({ id: 'f1' });

    await expect(promise).resolves.toEqual({ id: 'f1' });
  });

  it('create posts the payload', async () => {
    const payload = { name: 'Block A', address: '1 Main St', location: { longitude: 5.5, latitude: 7.2 } };

    const promise = service.create(payload);
    const req = http.expectOne(api);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ id: 'f1' });

    await expect(promise).resolves.toEqual({ id: 'f1' });
  });

  it('deleteDocument sends a DELETE for the document', async () => {
    const promise = service.deleteDocument('f1', 'd1');
    const req = http.expectOne(`${api}/f1/documents/d1`);
    expect(req.request.method).toBe('DELETE');
    req.flush({ message: 'Deleted' });

    await expect(promise).resolves.toEqual({ message: 'Deleted' });
  });

  it('uploadDocument posts form data and reports progress', () => {
    const file = new File([ 'content' ], 'lease.pdf');
    const events: HttpEventType[] = [];

    service.uploadDocument('f1', { type: 'TenancyAgreement', file }).subscribe(e => events.push(e.type));
    const req = http.expectOne(`${api}/f1/documents`);

    expect(req.request.method).toBe('POST');
    expect(req.request.reportProgress).toBe(true);
    const body = req.request.body as FormData;
    expect(body.get('type')).toBe('TenancyAgreement');
    expect((body.get('file') as File).name).toBe('lease.pdf');

    req.flush({ id: 'd1' });
    expect(events).toContain(HttpEventType.Response);
  });
});
