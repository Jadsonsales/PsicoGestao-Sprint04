// Este arquivo define as rotas da aplicação, incluindo a rota de login, a rota principal com o componente Shell e suas rotas filhas (agenda, pacientes, financeiro e planejamento), além de uma rota curinga para redirecionar para a agenda caso nenhuma outra rota seja correspondida.
import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth-guard';
import { Login } from './features/auth/login/login';
import { Shell } from './layout/shell/shell';
import { Agenda } from './features/agenda/agenda/agenda';
import { Pacientes } from './features/pacientes/pacientes/pacientes';
import { Financeiro } from './features/financeiro/financeiro/financeiro';
import { Planejamento } from './features/planejamento/planejamento/planejamento';
import { Prontuario } from './features/prontuario/prontuario';
export const routes: Routes = [ // Define a rota de login, que renderiza o componente Login.
  { path: 'login', component: Login }, // Define a rota principal, que renderiza o componente Shell e aplica o guardião de autenticação (authGuard) para proteger as rotas filhas.
  {
    path: '',
    component: Shell,
    canActivate: [authGuard], // Define as rotas filhas da rota principal protegidas pelo authGuard.
    children: [
      { path: '', redirectTo: 'agenda', pathMatch: 'full' }, // Define a rota padrão que redireciona para a agenda.
      { path: 'agenda', component: Agenda }, // Define a rota para a agenda clínica.
      { path: 'pacientes', component: Pacientes }, // Define a rota para o cadastro de pacientes.
      { path: 'prontuario', component: Prontuario }, // Define a rota para o prontuário do paciente.
      { path: 'financeiro', component: Financeiro }, // Define a rota para o controle financeiro.
      { path: 'planejamento', component: Planejamento } // Define a rota para o planejamento financeiro e precificação de sessões.
    ]
  },
  { path: '**', redirectTo: 'agenda' } // Define uma rota curinga que redireciona para a agenda caso nenhuma outra rota seja correspondida.
];