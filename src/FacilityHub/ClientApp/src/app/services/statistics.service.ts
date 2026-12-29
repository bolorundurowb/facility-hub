import { Inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { asPromise } from '../utils';
import { DashboardInsightsRes } from '../models/dashboard-insights';

@Injectable({
  providedIn: 'root'
})
export class StatisticsService {
  private readonly apiBaseUrl;

  constructor(private http: HttpClient, @Inject('BASE_URL') baseUrl: string) {
    this.apiBaseUrl = `${baseUrl}api/statistics`;
  }

  get(): Promise<any> {
    return asPromise(this.http.get<any>(this.apiBaseUrl));
  }

  getInsights(): Promise<DashboardInsightsRes> {
    return asPromise(this.http.get<DashboardInsightsRes>(`${this.apiBaseUrl}/insights`));
  }
}
