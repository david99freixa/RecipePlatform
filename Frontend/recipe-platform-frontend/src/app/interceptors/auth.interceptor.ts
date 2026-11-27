import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';

import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {

  // Obter o Service de autenticação
  const authService = inject(AuthService);

  // Consultar o utilizador autenticado
  const user = authService.currentUser();

  // Confirmar que o pedido é para a nossa WebAPI
  const isOurApi = req.url.startsWith(
    'https://localhost:7068/api/'
  );

  // Não enviar o token no Login ou Sign Up
  const isAuthRequest =
    req.url === 'https://localhost:7068/api/auth/login' ||
    req.url === 'https://localhost:7068/api/auth/register';

  if (!isOurApi || isAuthRequest || !user?.token) {
    return next(req);
  }

  // Verificar se o token expirou
  if (new Date(user.expiresAt).getTime() <= Date.now()) {
    authService.logout();
    return next(req);
  }

  // Criar uma cópia do pedido com o JWT
  const authenticatedRequest = req.clone({
    setHeaders: {
      Authorization: `Bearer ${user.token}`
    }
  });

  // Enviar o pedido autenticado
  return next(authenticatedRequest);
};
