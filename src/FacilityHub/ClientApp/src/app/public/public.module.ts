import { NgModule } from '@angular/core';
import { PublicRoutingModule } from './public-routing.module';
import { HomeComponent } from './home/home.component';
import { HomePreviewComponent } from './home/home-preview.component';
import { PublicComponent } from './public.component';
import { SharedModule } from '../components';

@NgModule({
  declarations: [
    HomeComponent,
    HomePreviewComponent,
    PublicComponent,
  ],
  imports: [
    PublicRoutingModule,
    SharedModule,
  ]
})
export class PublicModule {
}
