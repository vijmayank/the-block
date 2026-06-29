import { render, screen, fireEvent } from '@testing-library/react'
import { FilterSidebar } from '../../components/FilterSidebar'

const makes = ['Toyota', 'Honda', 'Ford']

test('renders make options', () => {
  render(<FilterSidebar makes={makes} filters={{}} onChange={() => {}} />)
  makes.forEach(m => expect(screen.getByLabelText(m)).toBeInTheDocument())
})

test('calls onChange with make when checkbox clicked', () => {
  const onChange = vi.fn()
  render(<FilterSidebar makes={makes} filters={{}} onChange={onChange} />)
  fireEvent.click(screen.getByLabelText('Toyota'))
  expect(onChange).toHaveBeenCalledWith(expect.objectContaining({ make: 'Toyota' }))
})

test('calls onChange with undefined make when same make unchecked', () => {
  const onChange = vi.fn()
  render(<FilterSidebar makes={makes} filters={{ make: 'Toyota' }} onChange={onChange} />)
  fireEvent.click(screen.getByLabelText('Toyota'))
  expect(onChange).toHaveBeenCalledWith(expect.objectContaining({ make: undefined }))
})
