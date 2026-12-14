import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from '../services/auth';

// Interceptor HTTP personalizado para adicionar o token de autenticação às requisições HTTP. Este interceptor verifica se há um token disponível no serviço AuthService e, se houver, adiciona o cabeçalho Authorization com o token às requisições HTTP antes de enviá-las.
export const authInterceptor: HttpInterceptorFn = (req, next) => { // Define um interceptor HTTP personalizado que adiciona o token de autenticação às requisições HTTP. O interceptor verifica se há um token disponível no serviço AuthService e, se houver, adiciona o cabeçalho Authorization com o token às requisições HTTP antes de enviá-las.
  const token = inject(AuthService).getToken(); // Obtém o token de autenticação do serviço AuthService. O método getToken() retorna o token armazenado, se houver, ou null caso contrário.
  if (token) { // Verifica se o token de autenticação está disponível. Se estiver, o interceptor adiciona o cabeçalho Authorization com o token às requisições HTTP antes de enviá-las.
    req = req.clone({ // Clona a requisição HTTP original e adiciona o cabeçalho Authorization com o token de autenticação. O método clone() cria uma cópia da requisição original, permitindo que o interceptor modifique os cabeçalhos sem alterar a requisição original.
      setHeaders: { Authorization: `Bearer ${token}` } // Define o cabeçalho Authorization com o token de autenticação no formato Bearer. O token é incluído no cabeçalho para que o servidor possa validar a autenticação do usuário ao processar a requisição HTTP.
    });
  }
  return next(req);// Passa a requisição HTTP modificada (ou original, se não houver token) para o próximo interceptor na cadeia ou para o manipulador final da requisição. O método next() é chamado para continuar o processamento da requisição HTTP.
};