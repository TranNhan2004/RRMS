import { Routes } from '@angular/router';

import { RoleCode } from './core/enums/uam';
import { authGuard } from './core/guards/auth-guard';
import { authorizationGuard } from './core/guards/authorization-guard';
import { guestGuard } from './core/guards/guest-guard';

import { Login } from './pages/auth/login/login';
import { Register } from './pages/auth/register/register';
import { Home } from './pages/home/home';
import { NotFound } from './pages/not-found/not-found';

export const routes: Routes = [
  // Public routes
  {
    path: 'auth/login',
    title: 'Đăng nhập',
    component: Login,
    canActivate: [guestGuard],
  },
  {
    path: 'auth/register',
    title: 'Đăng ký',
    component: Register,
    canActivate: [guestGuard],
  },
  {
    path: 'verify-email',
    pathMatch: 'full',
    redirectTo: 'auth/register',
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'home',
  },
  {
    path: 'home',
    title: 'Trang chủ',
    component: Home,
  },

  // Protected routes
  {
    path: '',
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    children: [
      {
        path: 'admin-settings',
        children: [
          {
            path: 'users-management',
            title: 'QL người dùng',
            canActivate: [authorizationGuard],
            data: {
              roles: [RoleCode.SuperAdmin, RoleCode.Admin],
            },
            loadComponent: () =>
              import('./pages/admin-settings/users-management/users-management').then(
                (module) => module.UsersManagement,
              ),
          },
        ],
      },
      {
        path: '**',
        component: NotFound,
      },
    ],
  },
];
