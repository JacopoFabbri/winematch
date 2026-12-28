// Push notifications of WineMatch. The payload is encrypted for this browser (RFC 8291) and carries only data
// ({ type, actorName, url }): the texts are here, in the language chosen when push was enabled (?lang=).
const TEXTS = {
  it: {
    someone: 'Qualcuno',
    ChatStarted: '{name} ti ha scritto.',
    ChatBecamePermanent: '{name} ha risposto: la chat ora è definitiva.',
    LikeReceived: 'A {name} piace la tua scheda gusti.',
  },
  en: {
    someone: 'Someone',
    ChatStarted: '{name} sent you a message.',
    ChatBecamePermanent: '{name} replied: the chat is now permanent.',
    LikeReceived: '{name} likes your taste card.',
  },
  fr: {
    someone: "Quelqu'un",
    ChatStarted: '{name} vous a écrit.',
    ChatBecamePermanent: '{name} a répondu : la discussion est maintenant permanente.',
    LikeReceived: '{name} aime votre carte des goûts.',
  },
  de: {
    someone: 'Jemand',
    ChatStarted: '{name} hat dir geschrieben.',
    ChatBecamePermanent: '{name} hat geantwortet: Der Chat ist jetzt dauerhaft.',
    LikeReceived: '{name} gefällt deine Geschmackskarte.',
  },
  es: {
    someone: 'Alguien',
    ChatStarted: '{name} te ha escrito.',
    ChatBecamePermanent: '{name} ha respondido: el chat ahora es permanente.',
    LikeReceived: 'A {name} le gusta tu ficha de gustos.',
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
