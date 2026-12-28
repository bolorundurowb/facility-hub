import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { FileDownloadService } from './file-download.service';
import { provideTestHttp } from '../../testing/providers';

describe('FileDownloadService', () => {
  const url = 'https://files.example.com/lease.pdf';
  let service: FileDownloadService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    service = TestBed.inject(FileDownloadService);
    http = TestBed.inject(HttpTestingController);
    URL.createObjectURL = vi.fn(() => 'blob:fake');
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  it('downloads the file as a blob and saves it under the given name', () => {
    let link: HTMLAnchorElement | undefined;
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      link = this;
    });

    service.downloadFile(url, 'd1-lease.pdf');
    const req = http.expectOne(url);
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob([ 'content' ]));

    expect(click).toHaveBeenCalledOnce();
    expect(link?.download).toBe('d1-lease.pdf');
    expect(link?.href).toBe('blob:fake');
  });

  it('logs a failed download without throwing', () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => {});

    service.downloadFile(url, 'd1-lease.pdf');
    http.expectOne(url).flush(new Blob(), { status: 404, statusText: 'Not Found' });

    expect(error).toHaveBeenCalledWith('Error downloading file:', expect.anything());
  });
});
