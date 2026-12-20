import { Component } from '@angular/core';

@Component({
  selector: 'app-department',
  imports: [],
  templateUrl: './department.html',
  styleUrl: './department.css'
})
export class Department {

  components = [
    {
      reference: 'CLM-001',
      name: 'Vehicle damage',
      status: 'In department'
    },
    {
      reference: 'CLM-002',
      name: 'Inspection',
      status: 'Awaiting information'
    },
    {
      reference: 'CLM-003',
      name: 'Assessment',
      status: 'Approved'
    }
  ];

}
