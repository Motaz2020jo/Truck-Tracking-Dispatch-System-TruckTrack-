import { Component, computed, inject, signal } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';
import { RouterOutlet } from '@angular/router';
import { PublicHeaderComponent } from '../components/public-header/public-header.component';
import { PublicFooterComponent } from '../components/public-footer/public-footer.component';

@Component({
  selector: 'app-public-layout',
  imports: [RouterOutlet, PublicHeaderComponent, PublicFooterComponent],
  templateUrl: './public-layout.component.html',
  styleUrl: './public-layout.component.css',
})
export class PublicLayoutComponent {
  private readonly sanitizer = inject(DomSanitizer);
  private readonly _heroicCssPath = signal('templates/heroic/css/styles.css');

  readonly heroicStyleUrl = computed(() =>
    this.sanitizer.bypassSecurityTrustResourceUrl(this._heroicCssPath()),
  );
}
