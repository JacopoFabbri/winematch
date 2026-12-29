// Push notifications of WineMatch. The payload is encrypted for this browser (RFC 8291) and carries only data
// ({ type, actorName, url }): the texts are here, in the language chosen when push was enabled (?lang=).
const TEXTS = {
  it: {
    someone: 'Qualcuno',
    ChatStarted: '{name} ti ha scritto.',
    ChatBecamePermanent: '{name} ha risposto: la chat ora è definitiva.',
    LikeReceived: 'A {name} piace la tua scheda gusti.',
    FollowRequested: '{name} vuole seguirti.',
    PostTagged: '{name} ti ha taggato in un post.',
    PostCommented: '{name} ha commentato il tuo post.',
    PostLiked: 'A {name} piace il tuo post.',
    EventInvited: '{name} ti ha invitato a un evento.',
    EventAnswered: '{name} ha risposto al tuo evento.',
    EventCommented: '{name} ha commentato il tuo evento.',
    ContentRemoved: 'I moderatori hanno rimosso un tuo contenuto.',
  },
  en: {
    someone: 'Someone',
    ChatStarted: '{name} sent you a message.',
    ChatBecamePermanent: '{name} replied: the chat is now permanent.',
    LikeReceived: '{name} likes your taste card.',
    FollowRequested: '{name} wants to follow you.',
    PostTagged: '{name} tagged you in a post.',
    PostCommented: '{name} commented on your post.',
    PostLiked: '{name} likes your post.',
    EventInvited: '{name} invited you to an event.',
    EventAnswered: '{name} answered your event.',
    EventCommented: '{name} commented on your event.',
    ContentRemoved: 'The moderators removed some of your content.',
  },
  fr: {
    someone: "Quelqu'un",
    ChatStarted: '{name} vous a écrit.',
    ChatBecamePermanent: '{name} a répondu : la discussion est maintenant permanente.',
    LikeReceived: '{name} aime votre carte des goûts.',
    FollowRequested: '{name} souhaite vous suivre.',
    PostTagged: '{name} vous a identifié dans une publication.',
    PostCommented: '{name} a commenté votre publication.',
    PostLiked: '{name} aime votre publication.',
    EventInvited: '{name} vous a invité à un événement.',
    EventAnswered: '{name} a répondu à votre événement.',
    EventCommented: '{name} a commenté votre événement.',
    ContentRemoved: 'Les modérateurs ont supprimé un de vos contenus.',
  },
  de: {
    someone: 'Jemand',
    ChatStarted: '{name} hat dir geschrieben.',
    ChatBecamePermanent: '{name} hat geantwortet: Der Chat ist jetzt dauerhaft.',
    LikeReceived: '{name} gefällt deine Geschmackskarte.',
    FollowRequested: '{name} möchte dir folgen.',
    PostTagged: '{name} hat dich in einem Beitrag markiert.',
    PostCommented: '{name} hat deinen Beitrag kommentiert.',
    PostLiked: '{name} gefällt dein Beitrag.',
    EventInvited: '{name} hat dich zu einer Veranstaltung eingeladen.',
    EventAnswered: '{name} hat auf deine Veranstaltung geantwortet.',
    EventCommented: '{name} hat deine Veranstaltung kommentiert.',
    ContentRemoved: 'Die Moderation hat einen deiner Inhalte entfernt.',
  },
  es: {
    someone: 'Alguien',
    ChatStarted: '{name} te ha escrito.',
    ChatBecamePermanent: '{name} ha respondido: el chat ahora es permanente.',
    LikeReceived: 'A {name} le gusta tu ficha de gustos.',
    FollowRequested: '{name} quiere seguirte.',
    PostTagged: '{name} te ha etiquetado en una publicación.',
    PostCommented: '{name} ha comentado tu publicación.',
    PostLiked: 'A {name} le gusta tu publicación.',
    EventInvited: '{name} te ha invitado a un evento.',
    EventAnswered: '{name} ha respondido a tu evento.',
    EventCommented: '{name} ha comentado tu evento.',
    ContentRemoved: 'Los moderadores han eliminado uno de tus contenidos.',
  },
};

const texts = TEXTS[new URL(self.location.href).searchParams.get('lang')] || TEXTS.it;

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (event) => event.waitUntil(self.clients.claim()));

self.addEventListener('push', (event) => {
  let data = {};
  try {
    data = event.data ? event.data.json() : {};
  } catch {
    data = {};
  }

  const template = texts[data.type];
  if (!template) {
    return;
  }

  const body = template.replace('{name}', data.actorName || texts.someone);
  // The tag collapses a repeated delivery of the same notification into one.
  event.waitUntil(self.registration.showNotification('WineMatch', { body, tag: `${data.type}:${data.url}`, data: { url: data.url } }));
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  const url = event.notification.data && event.notification.data.url;
  // Only addresses of this site: the payload comes from the server, but a link elsewhere is never opened.
  if (typeof url !== 'string' || new URL(url, self.location.origin).origin !== self.location.origin) {
    return;
  }

  event.waitUntil(self.clients.openWindow(url));
});
