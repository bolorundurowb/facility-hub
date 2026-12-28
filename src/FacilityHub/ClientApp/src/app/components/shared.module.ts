import { NgModule } from '@angular/core';
import { IconComponent } from './icon.component';
import { LogoComponent } from './logo.component';
import { ThemeSwitcherComponent } from './theme-switcher.component';

@NgModule({
  declarations: [ IconComponent, LogoComponent, ThemeSwitcherComponent ],
  exports: [ IconComponent, LogoComponent, ThemeSwitcherComponent ],
})
export class SharedModule {
}
