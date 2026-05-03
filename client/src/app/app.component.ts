import { Component, OnInit } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { SignalRService } from './services/signalr.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <div class="app-shell">
      <nav class="navbar">
        <a href="/" class="logo">
          <span class="logo-icon">💸</span>
          <span class="logo-text">SmartSplit</span>
        </a>
        <span class="tagline">Split expenses. Minimize transfers.</span>
      </nav>
      <main>
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .app-shell { min-height: 100vh; background: #f5f6fa; }
    .navbar { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white;
              padding: 0.8rem 2rem; display: flex; align-items: center; justify-content: space-between;
              box-shadow: 0 2px 10px rgba(102,126,234,0.3); }
    .logo { display: flex; align-items: center; gap: 0.5rem; text-decoration: none; color: white; }
    .logo-icon { font-size: 1.5rem; }
    .logo-text { font-size: 1.3rem; font-weight: 700; letter-spacing: -0.5px; }
    .tagline { font-size: 0.85rem; opacity: 0.8; }
    main { padding: 1rem; }
  `]
})
export class AppComponent implements OnInit {
  constructor(private signalR: SignalRService) {}

  ngOnInit(): void {
    this.signalR.start();
  }
}
