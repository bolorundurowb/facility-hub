import { NgModule } from '@angular/core';
import { FacilitiesComponent } from './facilities/facilities.component';
import { DashboardRoutingModule } from './dashboard-routing.module';
import { DashboardComponent } from './dashboard.component';
import {
  AlertComponent,
  BadgeComponent,
  ButtonCloseDirective,
  ButtonDirective,
  ButtonGroupComponent,
  CalloutComponent,
  CardBodyComponent,
  CardComponent,
  CardHeaderComponent,
  CardImgDirective,
  CardTextDirective,
  CardTitleDirective,
  ColComponent,
  ColDirective,
  ContainerComponent,
  DropdownComponent,
  DropdownItemDirective,
  DropdownMenuDirective,
  DropdownToggleDirective,
  FormControlDirective,
  FormDirective,
  FormLabelDirective,
  FormSelectDirective,
  FormTextDirective,
  GutterDirective,
  HeaderComponent, InputGroupComponent,
  ModalBodyComponent,
  ModalComponent,
  ModalFooterComponent,
  ModalHeaderComponent,
  ModalTitleDirective,
  NavItemComponent,
  NavLinkDirective,
  PopoverDirective,
  RowComponent,
  SidebarBrandComponent,
  SidebarComponent,
  SidebarNavComponent,
  SidebarTogglerDirective,
  SpinnerComponent,
  TableDirective,
  NavbarComponent,
  NavbarNavComponent,
  NavbarBrandDirective,
  NavbarTogglerDirective,
  CollapseDirective
} from '@coreui/angular';
import { CommonModule } from '@angular/common';
import { IconComponent, IconDirective } from '@coreui/icons-angular';
import { HomeComponent } from './home/home.component';
import { LeafletModule } from '@bluehalo/ngx-leaflet';
import { FormsModule } from '@angular/forms';
import { FacilityDetailsComponent } from './facility-details/facility-details.component';
import { NgxFilesizeModule } from 'ngx-filesize';
import { TruncateModule } from '@yellowspot/ng-truncate';
import { IssuesComponent } from './issues/issues.component';
import { WidgetComponent } from '../components';
import { ProfileComponent } from './profile/profile.component';
import { IssueDetailsComponent } from './issue-details/issue-details.component';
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
    WidgetComponent,
    FhDatePipe,
  ],
  imports: [
    CommonModule,
    LeafletModule,
    DashboardRoutingModule,
    SidebarComponent,
    SidebarBrandComponent,
    SidebarNavComponent,
    SidebarTogglerDirective,
    NavItemComponent,
    NavLinkDirective,
    IconComponent,
    IconDirective,
    HeaderComponent,
    ContainerComponent,
    RowComponent,
    ColComponent,
    CardComponent,
    CardBodyComponent,
    CardHeaderComponent,
    CardTextDirective,
    ButtonDirective,
    CardImgDirective,
    GutterDirective,
    CardTitleDirective,
    ColDirective,
    CalloutComponent,
    ModalComponent,
    ModalHeaderComponent,
    ButtonCloseDirective,
    ModalTitleDirective,
    ModalFooterComponent,
    ModalBodyComponent,
    FormDirective,
    FormControlDirective,
    FormLabelDirective,
    FormsModule,
    FormTextDirective,
    AlertComponent,
    SpinnerComponent,
    TableDirective,
    BadgeComponent,
    PopoverDirective,
    ButtonGroupComponent,
    NgxFilesizeModule,
    TruncateModule,
    FormSelectDirective,
    InputGroupComponent,
    NavbarComponent,
    NavbarNavComponent,
    NavbarBrandDirective,
    NavbarTogglerDirective,
    CollapseDirective,
    DropdownComponent,
    DropdownItemDirective,
    DropdownMenuDirective,
    DropdownToggleDirective
  ],
})
export class DashboardModule {
}
