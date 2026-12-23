import {
  Component,
  ElementRef,
  OnInit,
  afterRenderEffect,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { ChatService } from './chat.service';

// The customer's landing page: the whole app for a customer is this one chat.
@Component({
  selector: 'app-chat-page',
  templateUrl: './chat-page.html',
  styleUrl: './chat-page.css',
  // One ChatService per visit, so leaving and coming back starts a fresh conversation.
  providers: [ChatService],
})
export class ChatPage implements OnInit {
  protected readonly chat = inject(ChatService);
  protected readonly draft = signal('');
  protected readonly canSend = computed(() => this.draft().trim() !== '' && !this.chat.busy());

  private readonly log = viewChild.required<ElementRef<HTMLElement>>('log');

  constructor() {
    // After each render with new messages, scroll to the newest one.
    afterRenderEffect(() => {
      this.chat.messages();
      this.chat.busy();
      const log = this.log().nativeElement;
      log.scrollTop = log.scrollHeight;
    });
  }

  ngOnInit(): void {
    void this.chat.start();
  }

  protected onInput(event: Event): void {
    this.draft.set((event.target as HTMLInputElement).value);
  }

  protected onFile(picker: HTMLInputElement): void {
    const file = picker.files?.[0];
    // Emptied so that choosing the same file again still counts as a change.
    picker.value = '';
    if (file) {
      void this.chat.sendFile(file);
    }
  }

  protected submit(event: Event, box: HTMLInputElement): void {
    event.preventDefault();
    if (!this.canSend()) {
      return;
    }
    const text = this.draft();
    // Clear the box directly. A [value] binding would miss this when the text
    // changes and is cleared before Angular renders in between.
    box.value = '';
    this.draft.set('');
    void this.chat.send(text);
  }
}
