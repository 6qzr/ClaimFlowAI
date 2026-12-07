import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChatMessage, ChatService } from '../core/chat/chat.service';

/** The customer landing page: the shared chat frame (design D8). */
@Component({
  selector: 'app-chat-page',
  imports: [FormsModule],
  providers: [ChatService],
  template: `
    <main class="chat">
      <header><h1>Aman Insurance · Claims</h1></header>

      <ol class="messages" aria-live="polite">
        @for (m of chat.messages(); track $index) {
          <li [class]="m.from" dir="auto">
            {{ m.text }}
            @if (m.status === 'failed') {
              <button type="button" class="resend" (click)="resend(m)">Not sent · Resend</button>
            }
          </li>
        }
      </ol>

      @if (chat.quickReplies().length) {
        <div class="quick">
          @for (q of chat.quickReplies(); track q) {
            <button type="button" [disabled]="chat.busy()" (click)="chat.send(q)">{{ q }}</button>
          }
        </div>
      }

      <form (ngSubmit)="send()">
        <input name="draft" [(ngModel)]="draft" dir="auto" autocomplete="off"
               placeholder="Type a message" aria-label="Message" />
        <button type="submit" [disabled]="chat.busy() || !draft().trim()">Send</button>
      </form>
    </main>
  `,
  styles: `
    .chat { max-width: 640px; margin: 0 auto; display: flex; flex-direction: column; height: 100dvh; font-family: system-ui, sans-serif; }
    header h1 { font-size: 1.1rem; margin: 16px; }
    .messages { flex: 1; overflow-y: auto; list-style: none; margin: 0; padding: 0 16px; display: flex; flex-direction: column; gap: 8px; }
    .messages li { max-width: 80%; padding: 8px 12px; border-radius: 12px; white-space: pre-wrap; }
    .bot { align-self: flex-start; background: #eef1f4; }
    .customer { align-self: flex-end; background: #1f5fa8; color: #fff; }
    .resend { display: block; margin-top: 4px; background: none; border: 0; color: #ffd6d6; cursor: pointer; padding: 0; }
    .quick { display: flex; flex-wrap: wrap; gap: 8px; padding: 8px 16px; }
    .quick button { border: 1px solid #1f5fa8; background: #fff; color: #1f5fa8; border-radius: 16px; padding: 6px 12px; cursor: pointer; }
    form { display: flex; gap: 8px; padding: 16px; }
    input { flex: 1; padding: 10px; border: 1px solid #c4cbd3; border-radius: 8px; font: inherit; }
  `,
})
export class ChatPage implements OnInit {
  protected readonly chat = inject(ChatService);
  protected readonly draft = signal('');

  ngOnInit(): void {
    void this.chat.begin();
  }

  protected async send(): Promise<void> {
    const text = this.draft();
    this.draft.set('');
    await this.chat.send(text);
  }

  protected resend(message: ChatMessage): void {
    void this.chat.resend(message);
  }
}
