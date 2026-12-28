import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { IssuesService } from './issues.service';
import { IssueTransitions } from '../models';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('IssuesService', () => {
  const api = `${BASE_URL}api/issues`;
  let service: IssuesService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    service = TestBed.inject(IssuesService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it.each([
    [ 'getAll', () => service.getAll(), api ],
    [ 'getOne', () => service.getOne('i1'), `${api}/i1` ],
    [ 'getOneDocuments', () => service.getOneDocuments('i1'), `${api}/i1/documents` ],
    [ 'getOneLogs', () => service.getOneLogs('i1'), `${api}/i1/logs` ],
    [ 'getOneComments', () => service.getOneComments('i1'), `${api}/i1/comments` ],
  ])('%s sends a GET to the right URL', async (_, call, url) => {
    const promise = call();
    const req = http.expectOne(url);
    expect(req.request.method).toBe('GET');
    req.flush([]);

    await expect(promise).resolves.toEqual([]);
  });

  it('report posts the payload with the facility ID', async () => {
    const payload: any = { description: 'Leaking tap' };

    const promise = service.report('f1', payload);
    const req = http.expectOne(`${api}/report`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ description: 'Leaking tap', facilityId: 'f1' });
    req.flush({ id: 'i1' });

    await expect(promise).resolves.toEqual({ id: 'i1' });
  });

  it.each(Object.values(IssueTransitions))('transition sends a PATCH to the %s endpoint', async (transition) => {
    const payload = { notes: 'Done' };

    const promise = service.transition('i1', transition, payload);
    const req = http.expectOne(`${api}/i1/${transition}`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual(payload);
    req.flush({ id: 'i1' });

    await expect(promise).resolves.toEqual({ id: 'i1' });
  });

  it('uploadDocument posts form data and reports progress', () => {
    const file = new File([ 'img' ], 'leak.jpg');

    service.uploadDocument('i1', { type: 'IssueEvidence', file }).subscribe();
    const req = http.expectOne(`${api}/i1/documents`);

    expect(req.request.method).toBe('POST');
    expect(req.request.reportProgress).toBe(true);
    const body = req.request.body as FormData;
    expect(body.get('type')).toBe('IssueEvidence');
    expect((body.get('file') as File).name).toBe('leak.jpg');
    req.flush({});
  });

  it('addComment posts the comment body', async () => {
    const promise = service.addComment('i1', 'We will send a plumber.');
    const req = http.expectOne(`${api}/i1/comments`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ body: 'We will send a plumber.' });
    req.flush({ id: 'c1' });

    await expect(promise).resolves.toEqual({ id: 'c1' });
  });

  it('deleteDocument sends a DELETE for the document', async () => {
    const promise = service.deleteDocument('i1', 'd1');
    const req = http.expectOne(`${api}/i1/documents/d1`);
    expect(req.request.method).toBe('DELETE');
    req.flush({ message: 'Deleted' });

    await expect(promise).resolves.toEqual({ message: 'Deleted' });
  });
});
