import { BrowserModule } from '@angular/platform-browser';
import { NgModule } from '@angular/core';
import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi, withXhr } from '@angular/common/http';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { IconModule, IconSetService } from '@coreui/icons-angular';

import { AppComponent } from './app.component';
import { AppRoutingModule } from './app-routing.module';
import { SidebarModule, ToastModule } from '@coreui/angular';
import { AuthInterceptor, ErrorInterceptor } from './interceptors';
import { LeafletModule } from '@bluehalo/ngx-leaflet';
import { NotificationsComponent, WidgetComponent } from './components';

@NgModule({ declarations: [
        AppComponent,
        NotificationsComponent,
    ],
    bootstrap: [AppComponent], imports: [AppRoutingModule,
        BrowserModule,
        BrowserAnimationsModule,
        IconModule,
        LeafletModule,
        SidebarModule,
        ToastModule], providers: [
        { provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true },
        { provide: HTTP_INTERCEPTORS, useClass: ErrorInterceptor, multi: true },
        IconSetService,
        provideHttpClient(withXhr(), withInterceptorsFromDi()),
    ] })
export class AppModule {
}
