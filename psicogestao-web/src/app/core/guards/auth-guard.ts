import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from '../services/auth';

// Guard to protect routes that require authentication
export const authGuard: CanActivateFn = () => { // Define a guard function that checks if the user is authenticated
  const auth = inject(AuthService); // Usa a função de injeção para obter uma instância do AuthService
  const router = inject(Router); // Usa a função de injeção para obter uma instância do Router
  return auth.isAuthenticated() ? true : router.createUrlTree(['/login']); // If o usuário não estiver autenticado, redireciona para a página de login
};