import { Supervisor } from './supervisor';
import { describe, it, expect } from 'vitest';

describe('Supervisor', () => {

  it('should create the component', () => {
    const component = new Supervisor();

    expect(component).toBeTruthy();
  });

  it('should have three claims', () => {
    const component = new Supervisor();

    expect(component.claims.length).toBe(3);
  });

});