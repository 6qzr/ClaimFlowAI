import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';

import {
  PersonnelApi,
  PersonnelQueueItem
} from '../personnel-api';

@Component({
  selector: 'app-department',
  imports: [RouterLink, FormsModule],
  templateUrl: './department.html',
  styleUrl: '../personnel-dashboard.css'
})
export class Department implements OnInit {

  private api = inject(PersonnelApi);
  private route = inject(ActivatedRoute);

  realMode =
    this.route.snapshot.queryParamMap.get('mode') === 'real';
  components = signal<PersonnelQueueItem[]>([]);

  readonly inDepartmentCount = computed(() =>
    this.components().filter(
      component => component.status === 'InDepartment'
    ).length
  );

  readonly awaitingInformationCount = computed(() =>
    this.components().filter(
      component => component.status === 'AwaitingInformation'
    ).length
  );

  loading = signal(false);
  loggingIn = signal(false);
  error = signal('');

  username = '';
  password = '';

  // Check whether the department officer is signed in.
  isSignedIn(): boolean {

    if (!this.realMode) {
      return true;
    }

    const staff = this.api.staffSession();

    return staff?.role === 'department-officer' &&
      !!staff.departmentCode;
  }

  ngOnInit(): void {

    if (this.isSignedIn()) {
      this.loadQueue();
    }
  }

  // Sign in using real department credentials.
  login(): void {

    if (!this.username ||
      !this.password ||
      this.loggingIn()) {
      return;
    }

    this.error.set('');
    this.loggingIn.set(true);

    const password = this.password;
    this.password = '';

    this.api.login(this.username, password).subscribe({

      next: (staff) => {

        this.loggingIn.set(false);

        if (staff.role !== 'department-officer' ||
          !staff.departmentCode) {

          this.api.clearSession();

          this.error.set(
            'Department officer access is required.'
          );

          return;
        }

        this.loadQueue();
      },

      error: () => {

        this.loggingIn.set(false);

        this.error.set(
          'Unable to sign in. Check your credentials.'
        );
      }
    });
  }

  // Load department assignments.
  loadQueue(): void {

    if (!this.isSignedIn()) {
      return;
    }

    this.loading.set(true);
    this.error.set('');
    this.components.set([]);

    const request = this.realMode
      ? this.api.getRealQueue()
      : this.api.getQueue('department');

    request.subscribe({

      next: (data) => {

        this.components.set(data);
        this.loading.set(false);
      },

      error: (response) => {

        this.loading.set(false);

        if (this.realMode && response.status === 401) {

          this.api.clearSession();

          this.error.set(
            'Session expired. Please sign in again.'
          );

          return;
        }

        this.error.set(
          response.status === 403
            ? 'Department access is unavailable.'
            : 'Unable to load components.'
        );
      }
    });
  }
}