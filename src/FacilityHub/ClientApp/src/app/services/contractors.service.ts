import { HttpClient } from '@angular/common/http';
import { Inject, Injectable } from '@angular/core';
import { asPromise } from '../utils';

export interface ContractorDraft {
  name: string;
  phoneNumber: string;
  emailAddress: string;
  trade: string;
  notes: string;
}

export interface Contractor extends Omit<ContractorDraft, 'emailAddress' | 'notes'> {
  id: string;
  emailAddress: string | null;
  notes: string | null;
  archived: boolean;
}

@Injectable({ providedIn: 'root' })
export class ContractorsService {
  private readonly url: string;

  constructor(private http: HttpClient, @Inject('BASE_URL') baseUrl: string) {
    this.url = baseUrl + 'api/contractors';
  }

  getAll(): Promise<Contractor[]> {
    return asPromise(this.http.get<Contractor[]>(this.url));
  }

  save(draft: ContractorDraft, id?: string): Promise<Contractor> {
    return asPromise(id
      ? this.http.put<Contractor>(this.url + '/' + id, draft)
      : this.http.post<Contractor>(this.url, draft));
  }

  archive(id: string): Promise<unknown> {
    return asPromise(this.http.patch(this.url + '/' + id + '/archive', {}));
  }
}
