import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it } from 'vitest'

import { parseDay, parseTime } from '@/utils/format'

import { DateInput, DateTimeInput } from './DateInput'

describe('parseDay', () => {
  it('reads day first, European style', () => {
    expect(parseDay('30/06/2027')).toBe('2027-06-30')
    expect(parseDay('3-6-2027')).toBe('2027-06-03')
    expect(parseDay(' 03.06.2027 ')).toBe('2027-06-03')
  })

  it('refuses days that do not exist and American order', () => {
    expect(parseDay('31/06/2027')).toBeNull()
    expect(parseDay('06/30/2027')).toBeNull()
    expect(parseDay('2027-06-30')).toBeNull()
    expect(parseDay('30/06/27')).toBeNull()
  })
})

describe('parseTime', () => {
  it('reads 24-hour times', () => {
    expect(parseTime('22:00')).toBe('22:00')
    expect(parseTime('9.30')).toBe('09:30')
    expect(parseTime('24:00')).toBeNull()
    expect(parseTime('10:00 PM')).toBeNull()
  })
})

function Harness({ initial, withTime = false }: { initial: string; withTime?: boolean }) {
  const [value, setValue] = useState(initial)
  return (
    <form>
      {withTime ? (
        <DateTimeInput value={value} onChange={setValue} />
      ) : (
        <DateInput aria-label="Ends on" value={value} onChange={setValue} />
      )}
      <output>{value}</output>
    </form>
  )
}

describe('DateInput', () => {
  it('shows a saved day as dd/mm/yyyy and gives back the ISO day', async () => {
    render(<Harness initial="2027-06-30" />)
    const input = screen.getByLabelText('Ends on')
    expect(input).toHaveValue('30/06/2027')

    await userEvent.clear(input)
    await userEvent.type(input, '1/7/2027')
    expect(screen.getByRole('status')).toHaveTextContent('2027-07-01')
    await userEvent.tab()
    expect(input).toHaveValue('01/07/2027')
  })

  it('blocks the form while the text is not a date, and empty means no date', async () => {
    render(<Harness initial="" />)
    const input = screen.getByLabelText('Ends on')
    await userEvent.type(input, '31/02/2027')
    expect(input).toBeInvalid()
    expect(screen.getByRole('status')).toBeEmptyDOMElement()

    await userEvent.clear(input)
    expect(input).toBeValid()
  })
})

describe('DateTimeInput', () => {
  it('shows and gives back a day with a 24-hour time', async () => {
    render(<Harness initial="2027-06-30T22:00" withTime />)
    expect(screen.getByLabelText('Date')).toHaveValue('30/06/2027')
    const time = screen.getByLabelText('Time')
    expect(time).toHaveValue('22:00')

    await userEvent.clear(time)
    await userEvent.type(time, '9:30')
    expect(screen.getByRole('status')).toHaveTextContent('2027-06-30T09:30')
  })

  it('asks for the time when only the day is filled in', async () => {
    render(<Harness initial="" withTime />)
    await userEvent.type(screen.getByLabelText('Date'), '30/06/2027')
    expect(screen.getByLabelText('Time')).toBeInvalid()
    expect(screen.getByRole('status')).toBeEmptyDOMElement()
  })
})
