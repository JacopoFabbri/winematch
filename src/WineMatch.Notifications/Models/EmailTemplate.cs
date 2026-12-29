namespace WineMatch.Notifications.Models;

/// <summary>
/// Texts of the notification emails, one per language and type. Approved exception to "no user texts in the
/// backend": an email never passes through the site, so its text is written here, in the user's saved language.
/// </summary>
public sealed record EmailTemplate(string Subject, string Body, string Footer, string Someone)
{
    private static readonly Dictionary<(string Language, NotificationType Type), (string Subject, string Body)> Texts = new()
    {
        [("it", NotificationType.ChatStarted)] = ("{name} ti ha scritto su WineMatch", "{name} ti ha mandato un messaggio dalla pool.\n\nLeggilo e rispondi: {link}\n\nSe non rispondi entro 30 giorni la chat si cancella."),
        [("it", NotificationType.ChatBecamePermanent)] = ("{name} ti ha risposto", "{name} ha risposto al tuo messaggio: ora la chat è definitiva.\n\nApri la chat: {link}"),
        [("it", NotificationType.LikeReceived)] = ("A {name} piace la tua scheda", "{name} ha messo mi piace alla tua scheda gusti.\n\nGuarda i like ricevuti: {link}"),
        [("en", NotificationType.ChatStarted)] = ("{name} wrote to you on WineMatch", "{name} sent you a message from the pool.\n\nRead it and reply: {link}\n\nIf you don't reply within 30 days the chat is deleted."),
        [("en", NotificationType.ChatBecamePermanent)] = ("{name} replied to you", "{name} replied to your message: the chat is now permanent.\n\nOpen the chat: {link}"),
        [("en", NotificationType.LikeReceived)] = ("{name} likes your card", "{name} liked your taste card.\n\nSee the likes you received: {link}"),
        [("fr", NotificationType.ChatStarted)] = ("{name} t'a écrit sur WineMatch", "{name} t'a envoyé un message depuis le pool.\n\nLis-le et réponds : {link}\n\nSans réponse sous 30 jours, la conversation est supprimée."),
        [("fr", NotificationType.ChatBecamePermanent)] = ("{name} t'a répondu", "{name} a répondu à ton message : la conversation est maintenant permanente.\n\nOuvrir la conversation : {link}"),
        [("fr", NotificationType.LikeReceived)] = ("{name} aime ta fiche", "{name} a aimé ta fiche de goûts.\n\nVoir les likes reçus : {link}"),
        [("de", NotificationType.ChatStarted)] = ("{name} hat dir auf WineMatch geschrieben", "{name} hat dir aus dem Pool eine Nachricht geschickt.\n\nLies sie und antworte: {link}\n\nOhne Antwort innerhalb von 30 Tagen wird der Chat gelöscht."),
        [("de", NotificationType.ChatBecamePermanent)] = ("{name} hat dir geantwortet", "{name} hat auf deine Nachricht geantwortet: Der Chat ist jetzt dauerhaft.\n\nChat öffnen: {link}"),
        [("de", NotificationType.LikeReceived)] = ("{name} gefällt deine Karte", "{name} hat deine Geschmackskarte geliked.\n\nErhaltene Likes ansehen: {link}"),
        [("es", NotificationType.ChatStarted)] = ("{name} te ha escrito en WineMatch", "{name} te ha enviado un mensaje desde el pool.\n\nLéelo y responde: {link}\n\nSi no respondes en 30 días, el chat se borra."),
        [("es", NotificationType.ChatBecamePermanent)] = ("{name} te ha respondido", "{name} ha respondido a tu mensaje: ahora el chat es permanente.\n\nAbrir el chat: {link}"),
        [("es", NotificationType.LikeReceived)] = ("A {name} le gusta tu ficha", "{name} ha dado me gusta a tu ficha de gustos.\n\nVer los likes recibidos: {link}"),
        [("it", NotificationType.FollowRequested)] = ("{name} vuole seguirti", "{name} ha chiesto di seguirti su WineMatch.\n\nAccetta o rifiuta: {link}"),
        [("it", NotificationType.PostTagged)] = ("{name} ti ha taggato in un post", "{name} ti ha taggato in un assaggio.\n\nGuarda il post: {link}"),
        [("it", NotificationType.PostCommented)] = ("{name} ha commentato il tuo post", "{name} ha commentato un tuo assaggio.\n\nLeggi il commento: {link}"),
        [("it", NotificationType.PostLiked)] = ("A {name} piace il tuo post", "{name} ha messo mi piace a un tuo assaggio.\n\nGuarda il post: {link}"),
        [("en", NotificationType.FollowRequested)] = ("{name} wants to follow you", "{name} asked to follow you on WineMatch.\n\nAccept or decline: {link}"),
        [("en", NotificationType.PostTagged)] = ("{name} tagged you in a post", "{name} tagged you in a tasting.\n\nSee the post: {link}"),
        [("en", NotificationType.PostCommented)] = ("{name} commented on your post", "{name} commented on one of your tastings.\n\nRead the comment: {link}"),
        [("en", NotificationType.PostLiked)] = ("{name} likes your post", "{name} liked one of your tastings.\n\nSee the post: {link}"),
        [("fr", NotificationType.FollowRequested)] = ("{name} veut te suivre", "{name} a demandé à te suivre sur WineMatch.\n\nAccepter ou refuser : {link}"),
        [("fr", NotificationType.PostTagged)] = ("{name} t'a identifié dans une publication", "{name} t'a identifié dans une dégustation.\n\nVoir la publication : {link}"),
        [("fr", NotificationType.PostCommented)] = ("{name} a commenté ta publication", "{name} a commenté une de tes dégustations.\n\nLire le commentaire : {link}"),
        [("fr", NotificationType.PostLiked)] = ("{name} aime ta publication", "{name} a aimé une de tes dégustations.\n\nVoir la publication : {link}"),
        [("de", NotificationType.FollowRequested)] = ("{name} möchte dir folgen", "{name} möchte dir auf WineMatch folgen.\n\nAnnehmen oder ablehnen: {link}"),
        [("de", NotificationType.PostTagged)] = ("{name} hat dich in einem Beitrag markiert", "{name} hat dich in einer Verkostung markiert.\n\nBeitrag ansehen: {link}"),
        [("de", NotificationType.PostCommented)] = ("{name} hat deinen Beitrag kommentiert", "{name} hat eine deiner Verkostungen kommentiert.\n\nKommentar lesen: {link}"),
        [("de", NotificationType.PostLiked)] = ("{name} gefällt dein Beitrag", "{name} hat eine deiner Verkostungen geliked.\n\nBeitrag ansehen: {link}"),
        [("es", NotificationType.FollowRequested)] = ("{name} quiere seguirte", "{name} ha pedido seguirte en WineMatch.\n\nAcepta o rechaza: {link}"),
        [("es", NotificationType.PostTagged)] = ("{name} te ha etiquetado en una publicación", "{name} te ha etiquetado en una cata.\n\nVer la publicación: {link}"),
        [("es", NotificationType.PostCommented)] = ("{name} ha comentado tu publicación", "{name} ha comentado una de tus catas.\n\nLeer el comentario: {link}"),
        [("es", NotificationType.PostLiked)] = ("A {name} le gusta tu publicación", "{name} ha dado me gusta a una de tus catas.\n\nVer la publicación: {link}"),
        [("it", NotificationType.EventInvited)] = ("{name} ti ha invitato a un evento", "{name} ti ha girato un evento su WineMatch.\n\nGuarda l'invito: {link}"),
        [("it", NotificationType.EventAnswered)] = ("{name} ha risposto al tuo evento", "{name} ha risposto al tuo evento.\n\nGuarda chi partecipa: {link}"),
        [("it", NotificationType.EventCommented)] = ("{name} ha commentato il tuo evento", "{name} ha commentato un tuo evento.\n\nLeggi il commento: {link}"),
        [("en", NotificationType.EventInvited)] = ("{name} invited you to an event", "{name} forwarded you an event on WineMatch.\n\nSee the invitation: {link}"),
        [("en", NotificationType.EventAnswered)] = ("{name} answered your event", "{name} answered your event.\n\nSee who is coming: {link}"),
        [("en", NotificationType.EventCommented)] = ("{name} commented your event", "{name} commented one of your events.\n\nRead the comment: {link}"),
        [("fr", NotificationType.EventInvited)] = ("{name} t'a invité à un événement", "{name} t'a transféré un événement sur WineMatch.\n\nVoir l'invitation : {link}"),
        [("fr", NotificationType.EventAnswered)] = ("{name} a répondu à ton événement", "{name} a répondu à ton événement.\n\nVoir qui vient : {link}"),
        [("fr", NotificationType.EventCommented)] = ("{name} a commenté ton événement", "{name} a commenté un de tes événements.\n\nLire le commentaire : {link}"),
        [("de", NotificationType.EventInvited)] = ("{name} hat dich zu einem Event eingeladen", "{name} hat dir auf WineMatch ein Event weitergeleitet.\n\nEinladung ansehen: {link}"),
        [("de", NotificationType.EventAnswered)] = ("{name} hat auf dein Event geantwortet", "{name} hat auf dein Event geantwortet.\n\nSieh, wer kommt: {link}"),
        [("de", NotificationType.EventCommented)] = ("{name} hat dein Event kommentiert", "{name} hat eines deiner Events kommentiert.\n\nKommentar lesen: {link}"),
        [("es", NotificationType.EventInvited)] = ("{name} te ha invitado a un evento", "{name} te ha reenviado un evento en WineMatch.\n\nVer la invitación: {link}"),
        [("es", NotificationType.EventAnswered)] = ("{name} ha respondido a tu evento", "{name} ha respondido a tu evento.\n\nMira quién viene: {link}"),
        [("es", NotificationType.EventCommented)] = ("{name} ha comentado tu evento", "{name} ha comentado uno de tus eventos.\n\nLeer el comentario: {link}"),
        [("it", NotificationType.ContentRemoved)] = ("Un tuo contenuto è stato rimosso da WineMatch", "Un tuo contenuto è stato segnalato e i moderatori di WineMatch lo hanno rimosso.\n\nGuarda di quale contenuto si tratta: {link}"),
        [("en", NotificationType.ContentRemoved)] = ("Something you published was removed from WineMatch", "Something you published was reported and the WineMatch moderators removed it.\n\nSee what it was: {link}"),
        [("fr", NotificationType.ContentRemoved)] = ("Un de tes contenus a été retiré de WineMatch", "Un de tes contenus a été signalé et les modérateurs de WineMatch l'ont retiré.\n\nVoir de quel contenu il s'agit : {link}"),
        [("de", NotificationType.ContentRemoved)] = ("Einer deiner Inhalte wurde von WineMatch entfernt", "Einer deiner Inhalte wurde gemeldet und von den WineMatch-Moderatoren entfernt.\n\nSieh nach, um welchen Inhalt es geht: {link}"),
        [("es", NotificationType.ContentRemoved)] = ("Se ha retirado un contenido tuyo de WineMatch", "Un contenido tuyo fue denunciado y los moderadores de WineMatch lo han retirado.\n\nMira de qué contenido se trata: {link}"),
    };

    private static readonly Dictionary<string, (string Footer, string Someone)> Common = new(StringComparer.Ordinal)
    {
        ["it"] = ("Ricevi questa email perché l'hai attivata nelle notifiche di WineMatch. Per disattivarla: {settings}", "Qualcuno"),
        ["en"] = ("You get this email because you turned it on in the WineMatch notifications. To turn it off: {settings}", "Someone"),
        ["fr"] = ("Tu reçois cet e-mail parce que tu l'as activé dans les notifications de WineMatch. Pour le désactiver : {settings}", "Quelqu'un"),
        ["de"] = ("Du erhältst diese E-Mail, weil du sie in den WineMatch-Benachrichtigungen aktiviert hast. Zum Deaktivieren: {settings}", "Jemand"),
        ["es"] = ("Recibes este correo porque lo activaste en las notificaciones de WineMatch. Para desactivarlo: {settings}", "Alguien"),
    };

    /// <summary>The template in <paramref name="language"/>, Italian for an unknown one.</summary>
    public static EmailTemplate For(string language, NotificationType type)
    {
        var lang = Common.ContainsKey(language) ? language : NotificationLimits.DefaultLanguage;
        var (subject, body) = Texts[(lang, type)];
        var (footer, someone) = Common[lang];
        return new EmailTemplate(subject, body, footer, someone);
    }

    public EmailMessage Render(string to, string? actorName, string link, string settingsLink)
    {
        var name = string.IsNullOrWhiteSpace(actorName) ? Someone : actorName;
        var subject = Subject.Replace("{name}", name, StringComparison.Ordinal);
        var body = Body.Replace("{name}", name, StringComparison.Ordinal).Replace("{link}", link, StringComparison.Ordinal)
            + "\n\n--\n" + Footer.Replace("{settings}", settingsLink, StringComparison.Ordinal);
        return new EmailMessage(to, subject, body);
    }
}
