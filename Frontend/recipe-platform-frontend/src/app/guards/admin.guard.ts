import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const user = auth.currentUser();

  // Verificar se existe uma sessão válida
  if (!user || new Date(user.expiresAt).getTime() <= Date.now()) {
    auth.logout();

    return router.createUrlTree(['/login']);
  }

  // Impedir o acesso a utilizadores sem permissões
  if (user.role !== 'Admin') {
    return router.createUrlTree(['/']);
  }

  return true;
};
