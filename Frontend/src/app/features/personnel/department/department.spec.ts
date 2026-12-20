import { Department } from './department';
import { describe, it, expect } from 'vitest';

describe('Department', () => {

  it('should create the component', () => {
    const component = new Department();

    expect(component).toBeTruthy();
  });

  it('should have three components', () => {
    const component = new Department();

    expect(component.components.length).toBe(3);
  });

});
