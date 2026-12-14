import { ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { routes } from './app.routes';
import { authInterceptor } from './core/interceptors/auth-interceptor';

// Configuração principal da aplicação Angular, incluindo provedores de serviços essenciais como detecção de mudanças, roteamento e cliente HTTP com interceptadores.
export const appConfig: ApplicationConfig = { // Define a configuração principal da aplicação Angular, incluindo provedores de serviços essenciais como detecção de mudanças, roteamento e cliente HTTP com interceptadores.
  providers: [ // Define os provedores de serviços essenciais para a aplicação Angular, garantindo que os recursos necessários estejam disponíveis para os componentes e serviços da aplicação.
    provideRouter(routes), // Configura o roteamento da aplicação Angular, permitindo que os usuários naveguem entre diferentes páginas e componentes da aplicação com base nas rotas definidas no arquivo app.routes.ts.
    provideHttpClient(withInterceptors([authInterceptor])) // Configura o cliente HTTP da aplicação Angular, permitindo que os componentes e serviços façam requisições HTTP para APIs externas. O parâmetro withInterceptors é usado para adicionar interceptadores personalizados, como o authInterceptor, que pode ser usado para adicionar tokens de autenticação às requisições HTTP.
  ]
};