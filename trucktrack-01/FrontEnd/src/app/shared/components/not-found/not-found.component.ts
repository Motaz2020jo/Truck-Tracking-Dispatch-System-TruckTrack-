import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { DOCUMENT, Location } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';

@Component({
  selector: 'app-not-found',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './not-found.component.html',
  styleUrl: './not-found.component.css',
})
export class NotFoundComponent implements OnInit, OnDestroy {
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly document = inject(DOCUMENT);
  private styleLinkElement?: HTMLLinkElement;

  readonly currentPath = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => this.extractPath(event.urlAfterRedirects)),
    ),
    { initialValue: this.extractPath(this.router.url) },
  );

  ngOnInit(): void {
    const linkId = 'colorlib-notfound-css';
    if (!this.document.getElementById(linkId)) {
      const link = this.document.createElement('link');
      link.id = linkId;
      link.rel = 'stylesheet';
      link.href = '/notFound/css/style.css';
      this.document.head.appendChild(link);
      this.styleLinkElement = link;
    }
  }

  ngOnDestroy(): void {
    this.styleLinkElement?.remove();
  }



  private extractPath(url: string): string {
    return url.split(/[?#]/)[0] || '/';
  }
}