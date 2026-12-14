import { Component } from '@angular/core';

@Component({
  selector: 'app-supervisor',
  imports: [],
  templateUrl: './supervisor.html',
  styleUrl: './supervisor.css'
})
export class Supervisor {

  claims = [
    { reference: 'CLM-001', status: 'Received' },
    { reference: 'CLM-002', status: 'Under review' },
    { reference: 'CLM-003', status: 'Received' }
  ];

}
