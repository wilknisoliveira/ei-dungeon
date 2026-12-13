import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TERMS_VERSION } from 'src/app/types/auth/user-signup';

@Component({
    selector: 'app-terms',
    imports: [RouterLink],
    templateUrl: './terms.component.html',
    styleUrl: './legal-page.scss',
})
export class TermsComponent {
    readonly version = TERMS_VERSION;
}
