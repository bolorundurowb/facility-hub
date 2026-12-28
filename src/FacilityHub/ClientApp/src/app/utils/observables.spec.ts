import { Subject, of, throwError } from 'rxjs';
import { asPromise } from './observables';

describe('asPromise', () => {
  it('resolves with the first value', async () => {
    const subject = new Subject<number>();
    const promise = asPromise(subject);

    subject.next(1);
    subject.next(2);

    await expect(promise).resolves.toBe(1);
  });

  it('rejects with the error', async () => {
    await expect(asPromise(throwError(() => 'failed'))).rejects.toBe('failed');
  });

  it('is available on observables', async () => {
    await expect(of('value').asPromise()).resolves.toBe('value');
  });
});
