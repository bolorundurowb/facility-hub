import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  ModalBodyComponent,
  ModalComponent,
  ModalFooterComponent,
  ModalHeaderComponent,
  ModalTitleDirective
} from '@coreui/angular';
import { LeafletModule } from '@bluehalo/ngx-leaflet';
import { NgxFilesizeModule } from 'ngx-filesize';
import { TruncateModule } from '@yellowspot/ng-truncate';
import { DashboardRoutingModule } from './dashboard-routing.module';
import { DashboardComponent } from './dashboard.component';
import { FacilitiesComponent } from './facilities/facilities.component';
import { FacilityDetailsComponent } from './facility-details/facility-details.component';
import { HomeComponent } from './home/home.component';
import { IssuesComponent } from './issues/issues.component';
import { IssueDetailsComponent } from './issue-details/issue-details.component';
import { ProfileComponent } from './profile/profile.component';
import { SharedModule } from '../components/shared.module';
import { FhDatePipe } from '../pipes/fh-date.pipe';

@NgModule({
  declarations: [
    DashboardComponent,
    FacilitiesComponent,
    FacilityDetailsComponent,
    HomeComponent,
    IssuesComponent,
    IssueDetailsComponent,
    ProfileComponent,
    FhDatePipe,
  ],
  imports: [
    CommonModule,
    DashboardRoutingModule,
    FormsModule,
    LeafletModule,
    ModalBodyComponent,
    ModalComponent,
    ModalFooterComponent,
    ModalHeaderComponent,
    ModalTitleDirective,
    NgxFilesizeModule,
    SharedModule,
    TruncateModule,
  ],
})
export class DashboardModule {
}
