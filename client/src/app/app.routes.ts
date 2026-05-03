import { Routes } from '@angular/router';
import { GroupListComponent } from './components/group-list/group-list.component';
import { GroupDetailComponent } from './components/group-detail/group-detail.component';

export const routes: Routes = [
  { path: '', component: GroupListComponent },
  { path: 'groups/:id', component: GroupDetailComponent },
  { path: '**', redirectTo: '' }
];
