import { Component, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { Session, api } from './auth';

interface Entry {
  id: string;
  title: string;
  created: string;
}
interface Citation {
  chunkId: string;
  section: string;
  version: number;
  page: number | null;
}
interface Message {
  content: string;
  role: string;
  evidence: string;
}
interface Draft extends Entry {
  description: string;
  priority: string;
  category: string;
}
interface History {
  messages: Message[];
  drafts: Draft[];
}
interface Answer {
  answer: string;
  citations: Citation[];
  draft: Draft | null;
}
interface Order {
  id: string;
  number: string;
  status: string;
  expected: string;
  items: { product: string; quantity: number }[];
}
interface Ticket extends Draft {
  version: string;
  status: string;
  assigneeId: string | null;
  comments: { body: string; created: string }[];
  conversation: Message[];
}
interface Doc {
  id: string;
  name: string;
  version: number;
  state: string;
  active: boolean;
}
interface Staff {
  id: string;
  email: string;
  displayName: string;
  role: string;
}
interface Summary {
  delivered: number;
  uncertain: number;
  pending: number;
  customers: number;
  tickets: number;
  documents: number;
  calls: number;
  failures: number;
  averageMs: number | null;
  logs: { tool: string; success: boolean; durationMs: number; created: string }[];
}

@Component({
  selector: 'app-portal',
  imports: [RouterLink, RouterLinkActive, FormsModule, DatePipe],
  templateUrl: './portal.html',
})
export class Portal {
  session = inject(Session);
  user = this.session.user;
  private http = inject(HttpClient);
  private router = inject(Router);
  page = inject(ActivatedRoute).snapshot.url[0].path;
  email = '';
  password = '';
  name = '';
  question = '';
  comment = '';
  title = '';
  description = '';
  error = signal('');
  busy = signal(false);
  note = signal('');
  history = signal<Entry[]>([]);
  current = '';
  messages = signal<Message[]>([]);
  drafts = signal<Draft[]>([]);
  orders = signal<Order[]>([]);
  tickets = signal<Ticket[]>([]);
  ticket = signal<Ticket | null>(null);
  docs = signal<Doc[]>([]);
  users = signal<Staff[]>([]);
  stats = signal<Summary | null>(null);
  nav =
    this.user()?.role === 'Admin'
      ? ['home', 'knowledge', 'users', 'activity', 'profile']
      : this.user()?.role === 'SupportEmployee'
        ? ['home', 'tickets', 'profile']
        : ['home', 'chat', 'orders', 'tickets', 'profile'];
  labels: Record<string, string> = {
    home: 'Overview',
    chat: 'AI assistant',
    orders: 'My orders',
    tickets: this.user()?.role === 'Customer' ? 'My tickets' : 'Ticket queue',
    profile: 'Profile',
    knowledge: 'Knowledge base',
    users: 'People',
    activity: 'Agent activity',
  };
  constructor() {
    if (this.user() && ['login', 'register'].includes(this.page)) {
      void this.router.navigateByUrl('/home');
      return;
    }
    if (this.user()) this.work(() => this.refresh());
  }
  async work(fn: () => Promise<void>) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.note.set('');
    try {
      await fn();
    } catch (e: unknown) {
      const code = (e as { status?: number }).status;
      this.error.set(
        code === 502
          ? 'The assistant is unavailable. Your message was not sent successfully.'
          : code === 401
            ? 'Check your email and password.'
            : code === 409
              ? 'This record changed. Refresh and try again.'
              : code === 400
                ? 'Check the supplied details and try again.'
                : 'Could not complete this request. Please try again.',
      );
    } finally {
      this.busy.set(false);
    }
  }
  get<T>(path: string) {
    return firstValueFrom(this.http.get<T>(api + path));
  }
  post<T>(path: string, body: unknown = {}) {
    return firstValueFrom(this.http.post<T>(api + path, body));
  }
  signIn() {
    this.work(async () => {
      if (this.page === 'register')
        await this.post('/auth/register', {
          name: this.name,
          email: this.email,
          password: this.password,
        });
      await firstValueFrom(this.session.login(this.email, this.password));
      this.password = '';
      await this.router.navigateByUrl('/home');
    });
  }
  reload() {
    this.work(async () => {
      await this.refresh();
      if (this.current) {
        const h = await this.get<History>('/chat/conversations/' + this.current + '/messages');
        this.messages.set(h.messages);
        this.drafts.set(h.drafts);
      }
      const selected = this.ticket();
      if (selected) this.ticket.set(await this.get<Ticket>('/tickets/' + selected.id));
    });
  }
  async refresh() {
    const role = this.user()?.role;
    if (this.page === 'chat') this.history.set(await this.get<Entry[]>('/chat/conversations'));
    if (role === 'Customer' && ['home', 'orders'].includes(this.page))
      this.orders.set(await this.get<Order[]>('/orders'));
    if (role !== 'Admin' && ['home', 'tickets'].includes(this.page))
      this.tickets.set(await this.get<Ticket[]>('/tickets'));
    if (role === 'Admin' && ['home', 'activity'].includes(this.page))
      this.stats.set(await this.get<Summary>('/admin/overview'));
    if (this.page === 'knowledge') this.docs.set(await this.get<Doc[]>('/documents'));
    if (this.page === 'users') this.users.set(await this.get<Staff[]>('/admin/users'));
  }
  open(id: string) {
    this.work(async () => {
      const h: History = id
        ? await this.get<History>('/chat/conversations/' + id + '/messages')
        : { messages: [], drafts: [] };
      this.current = id;
      this.messages.set(h.messages);
      this.drafts.set(h.drafts);
      this.question = '';
    });
  }
  sources(m: Message): Citation[] {
    return JSON.parse(m.evidence || '[]');
  }
  send() {
    const message = this.question.trim();
    if (!message) return;
    this.work(async () => {
      if (!this.current) this.current = (await this.post<Entry>('/chat/conversations')).id;
      const reply = await this.post<Answer>('/chat/conversations/' + this.current + '/messages', {
        message,
      });
      this.messages.update((old) => [
        ...old,
        { role: 'user', content: message, evidence: '[]' },
        { role: 'assistant', content: reply.answer, evidence: JSON.stringify(reply.citations) },
      ]);
      if (reply.draft) this.drafts.update((old) => [...old, reply.draft!]);
      this.question = '';
      await this.refresh();
      setTimeout(() => document.getElementById('latest')?.scrollIntoView({ block: 'nearest' }));
    });
  }
  decide(d: Draft, action: string) {
    this.work(async () => {
      const result = await this.post<{ id: string }>('/ticket-drafts/' + d.id + '/' + action);
      this.drafts.update((ds) => ds.filter((x) => x.id !== d.id));
      this.note.set(action === 'confirm' ? 'Ticket created: ' + result.id : 'Draft rejected.');
    });
  }
  detail(id: string) {
    this.work(async () => {
      this.ticket.set(await this.get<Ticket>('/tickets/' + id));
    });
  }
  change(action: string, value: string) {
    this.work(async () => {
      const path = '/tickets/' + this.ticket()!.id;
      await this.post(path + '/' + action, { value, version: this.ticket()!.version });
      this.comment = '';
      this.ticket.set(await this.get<Ticket>(path));
      await this.refresh();
    });
  }
  create() {
    this.work(async () => {
      await this.post('/tickets', { title: this.title, description: this.description });
      this.title = this.description = '';
      await this.refresh();
    });
  }
  upload(el: HTMLInputElement) {
    const f = el.files?.[0];
    if (!f) return;
    this.work(async () => {
      const body = new FormData();
      body.append('file', f);
      await this.post('/documents', body);
      el.value = '';
      await this.refresh();
    });
  }
  documentAction(d: Doc, action: string) {
    if (action === 'delete' && !confirm('Delete this document version?')) return;
    this.work(async () => {
      const path = '/documents/' + d.id;
      if (action === 'delete') await firstValueFrom(this.http.delete(api + path));
      else await this.post(path + '/' + action);
      await this.refresh();
    });
  }
  role(u: Staff, role: string) {
    this.work(async () => {
      await firstValueFrom(this.http.put(api + '/admin/users/' + u.id + '/role', { role }));
      await this.refresh();
      this.note.set('Role updated.');
    });
  }
}
