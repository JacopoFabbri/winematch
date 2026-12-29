import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth/auth.guard';

// Every page is lazy: each one downloads only its own code (and the library components it uses).
// The paths are the same in every language: the language is the prefix of the build (/en/, /fr/, …).
export const routes: Routes = [
  {
    // Home: the own profile and taste card (a user without profile is sent to create it).
    path: '',
    loadComponent: () => import('./pages/profile/profile').then((m) => m.Profile),
    canActivate: [authGuard],
    title: 'WineMatch',
  },
  {
    path: 'profile/edit',
    loadComponent: () => import('./pages/profile-edit/profile-edit').then((m) => m.ProfileEdit),
    canActivate: [authGuard],
    title: $localize`:@@title.profileEdit:Il tuo profilo · WineMatch`,
  },
  {
    path: 'profile/:userId',
    loadComponent: () => import('./pages/profile/profile').then((m) => m.Profile),
    canActivate: [authGuard],
    title: $localize`:@@title.profile:Profilo · WineMatch`,
  },
  {
    path: 'feed',
    loadComponent: () => import('./pages/feed/feed').then((m) => m.Feed),
    canActivate: [authGuard],
    title: $localize`:@@title.feed:Feed · WineMatch`,
  },
  {
    path: 'posts/new',
    loadComponent: () => import('./pages/post-new/post-new').then((m) => m.PostNew),
    canActivate: [authGuard],
    title: $localize`:@@title.postNew:Nuovo post · WineMatch`,
  },
  {
    path: 'posts/:postId',
    loadComponent: () => import('./pages/post/post').then((m) => m.Post),
    canActivate: [authGuard],
    title: $localize`:@@title.post:Post · WineMatch`,
  },
  {
    // requests | followers | following (the notification of a follow request opens /follows/requests).
    path: 'follows/:list',
    loadComponent: () => import('./pages/follows/follows').then((m) => m.Follows),
    canActivate: [authGuard],
    title: $localize`:@@title.follows:Follower · WineMatch`,
  },
  { path: 'follows', redirectTo: 'follows/requests' },
  {
    // The catalog to browse (search, category), with "add to my card".
    path: 'catalog',
    loadComponent: () => import('./pages/catalog/catalog').then((m) => m.Catalog),
    canActivate: [authGuard],
    title: $localize`:@@title.catalog:Catalogo · WineMatch`,
  },
  {
    path: 'scan',
    loadComponent: () => import('./pages/scan/scan').then((m) => m.Scan),
    canActivate: [authGuard],
    title: $localize`:@@title.scan:Scansiona un'etichetta · WineMatch`,
  },
  {
    path: 'events',
    loadComponent: () => import('./pages/events/events').then((m) => m.Events),
    canActivate: [authGuard],
    title: $localize`:@@title.events:Eventi · WineMatch`,
  },
  {
    path: 'events/new',
    loadComponent: () => import('./pages/event-edit/event-edit').then((m) => m.EventEdit),
    canActivate: [authGuard],
    title: $localize`:@@title.eventNew:Nuovo evento · WineMatch`,
  },
  {
    path: 'events/invitations',
    loadComponent: () => import('./pages/event-invitations/event-invitations').then((m) => m.EventInvitations),
    canActivate: [authGuard],
    title: $localize`:@@title.eventInvitations:Inviti ricevuti · WineMatch`,
  },
  {
    path: 'events/:eventId',
    loadComponent: () => import('./pages/event/event').then((m) => m.EventDetail),
    canActivate: [authGuard],
    title: $localize`:@@title.event:Evento · WineMatch`,
  },
  {
    path: 'events/:eventId/edit',
    loadComponent: () => import('./pages/event-edit/event-edit').then((m) => m.EventEdit),
    canActivate: [authGuard],
    title: $localize`:@@title.eventEdit:Modifica evento · WineMatch`,
  },
  {
    path: 'pool',
    loadComponent: () => import('./pages/pool/pool').then((m) => m.Pool),
    canActivate: [authGuard],
    title: $localize`:@@title.pool:Pool · WineMatch`,
  },
  {
    path: 'likes',
    loadComponent: () => import('./pages/likes/likes').then((m) => m.Likes),
    canActivate: [authGuard],
    title: $localize`:@@title.likes:Like ricevuti · WineMatch`,
  },
  {
    path: 'chats',
    loadComponent: () => import('./pages/chats/chats').then((m) => m.Chats),
    canActivate: [authGuard],
    title: $localize`:@@title.chats:Chat · WineMatch`,
  },
  {
    path: 'chats/:chatId',
    loadComponent: () => import('./pages/chat/chat').then((m) => m.Chat),
    canActivate: [authGuard],
    title: $localize`:@@title.chat:Chat · WineMatch`,
  },
  {
    path: 'notifications',
    loadComponent: () => import('./pages/notifications/notifications').then((m) => m.Notifications),
    canActivate: [authGuard],
    title: $localize`:@@title.notifications:Notifiche · WineMatch`,
  },
  {
    path: 'notifications/settings',
    loadComponent: () => import('./pages/notification-settings/notification-settings').then((m) => m.NotificationSettings),
    canActivate: [authGuard],
    title: $localize`:@@title.notificationSettings:Impostazioni delle notifiche · WineMatch`,
  },
  {
    path: 'admin/drinks',
    loadComponent: () => import('./pages/admin-drinks/admin-drinks').then((m) => m.AdminDrinks),
    canActivate: [authGuard, adminGuard],
    title: $localize`:@@title.adminDrinks:Bevande da approvare · WineMatch`,
  },
  {
    path: 'admin/reports',
    loadComponent: () => import('./pages/admin-reports/admin-reports').then((m) => m.AdminReports),
    canActivate: [authGuard, adminGuard],
    title: $localize`:@@title.adminReports:Segnalazioni · WineMatch`,
  },
  {
    path: 'blocked',
    loadComponent: () => import('./pages/blocked/blocked').then((m) => m.Blocked),
    canActivate: [authGuard],
    title: $localize`:@@title.blocked:Utenti bloccati · WineMatch`,
  },
  {
    // Open without an account: it must be readable before signing up.
    path: 'privacy',
    loadComponent: () => import('./pages/privacy/privacy').then((m) => m.Privacy),
    title: $localize`:@@title.privacy:Privacy · WineMatch`,
  },
  {
    // The gateway sends the browser here after a failed login (?error=LOGIN_FAILED) and after the logout.
    path: 'login',
    loadComponent: () => import('./pages/login/login').then((m) => m.Login),
    title: $localize`:@@title.login:Accedi · WineMatch`,
  },
  {
    path: 'no-access',
    loadComponent: () => import('./pages/no-access/no-access').then((m) => m.NoAccess),
    title: $localize`:@@title.noAccess:Verifica dell'età · WineMatch`,
  },
  { path: '**', redirectTo: '' },
];
