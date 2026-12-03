import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth.service';
import { RecipeNotificationService } from './services/recipe-notification.service';

@Component({
  imports: [RouterOutlet, RouterLink],
  selector: 'app-root',
  styleUrl: './app.component.css',
  templateUrl: './app.component.html',
})
export class App {
  protected readonly title = signal('recipe-platform-frontend');

  readonly auth = inject(AuthService);
  readonly notifications = inject(RecipeNotificationService);
  private readonly router = inject(Router);

  // Terminar sessão e regressar ao início
  logout(): void {
    this.auth.logout();
    this.router.navigateByUrl('/');
  }
}
