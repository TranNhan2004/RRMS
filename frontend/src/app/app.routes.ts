import { Routes } from '@angular/router';

import { RoleCode } from './core/enums/uam';
import { authGuard } from './core/guards/auth-guard';
import { authorizationGuard } from './core/guards/authorization-guard';
import { guestGuard } from './core/guards/guest-guard';

import { Home } from './pages/home/home';
import { Login } from './pages/login/login';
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
              roles: [RoleCode.Admin],
            },
            component: NotFound,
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
