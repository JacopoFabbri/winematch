import { UiLabels } from '@jacopofabbri/ui-kit';

/** Texts of the component library in the language of the build (the library defaults are English). */
export const UI_LABELS: Partial<UiLabels> = {
  themeAuto: $localize`:@@ui.themeAuto:Automatico`,
  themeLight: $localize`:@@ui.themeLight:Chiaro`,
  themeDark: $localize`:@@ui.themeDark:Scuro`,
  themeTitle: $localize`:@@ui.themeTitle:Tema: {label}`,
  loading: $localize`:@@ui.loading:Caricamento…`,
  close: $localize`:@@ui.close:Chiudi`,
  search: $localize`:@@ui.search:Cerca`,
  loadMore: $localize`:@@ui.loadMore:Carica altri`,
  chooseImage: $localize`:@@ui.chooseImage:Scegli un'immagine`,
  replaceImage: $localize`:@@ui.replaceImage:Sostituisci`,
  removeImage: $localize`:@@ui.removeImage:Rimuovi`,
  imageTooLarge: $localize`:@@ui.imageTooLarge:Il file supera {max}.`,
  imageWrongType: $localize`:@@ui.imageWrongType:Sono accettati solo file {types}.`,
  uploading: $localize`:@@ui.uploading:Caricamento in corso…`,
  previous: $localize`:@@ui.previous:Precedente`,
  next: $localize`:@@ui.next:Successivo`,
  collapseMenu: $localize`:@@ui.collapseMenu:Riduci il menu`,
  expandMenu: $localize`:@@ui.expandMenu:Espandi il menu`,
  dragToReorder: $localize`:@@ui.dragToReorder:Trascina per riordinare`,
};
