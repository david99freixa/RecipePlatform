import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthService } from '../services/auth.service';

export const profileGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const user = auth.currentUser();

  // Verificar se existe uma sessão válida
  if (user && new Date(user.expiresAt).getTime() > Date.now()) {
    return true;
  }

  // Limpar uma eventual sessão expirada
  auth.logout();

  // Redirecionar para a página de Login
  return router.createUrlTree(['/login']);
};
