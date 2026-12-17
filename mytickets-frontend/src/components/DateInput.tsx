import { useState } from 'react'

import { t } from '@/lib/i18n'
import { calendarDay, parseDay, parseTime } from '@/utils/format'

/*
 * Date fields typed the European way (30/06/2027, 22:00), whatever language the visitor's browser or computer
 * is set to. The browser's own date pickers follow that setting and show 06/30/2027 or 10:00 PM on an
 * American setup, so these are plain text fields instead.
 *
 * Values travel in the same shape as the browser's fields would give: "2027-06-30" and "2027-06-30T22:00",
 * and "" when empty. Text that isn't a date yet keeps the form from being sent, with a message saying why.
 * The field takes its value when it first shows; forms only change it by typing.
 */

type DateInputProps = {
  /** "2027-06-30", or "" for none. */
  value: string
  onChange: (value: string) => void
  required?: boolean
  'aria-label'?: string
}

export function DateInput({ value, onChange, required, 'aria-label': ariaLabel }: DateInputProps) {
  const [text, setText] = useState(() => (value ? calendarDay(value) : ''))
  const problem = text.trim() && parseDay(text) === null ? t('Enter a date like 30/06/2027.') : ''

  return (
    <input
      inputMode="numeric"
      placeholder={t('dd/mm/yyyy')}
      autoComplete="off"
      aria-label={ariaLabel}
      required={required}
      value={text}
      ref={(input) => input?.setCustomValidity(problem)}
      onChange={(e) => {
        setText(e.target.value)
        onChange(e.target.value.trim() ? (parseDay(e.target.value) ?? '') : '')
      }}
      onBlur={() => {
        const day = parseDay(text)
        if (day) setText(calendarDay(day))
      }}
    />
  )
}

type DateTimeInputProps = {
  /** "2027-06-30T22:00", or "" for none. */
  value: string
  onChange: (value: string) => void
  required?: boolean
}

/** A day and a time of day, side by side. Both empty means no moment; one without the other isn't sent. */
export function DateTimeInput({ value, onChange, required }: DateTimeInputProps) {
  const [day, setDay] = useState(value.slice(0, 10))
  const [timeText, setTimeText] = useState(value.slice(11, 16))
  const time = parseTime(timeText)
  const timeProblem =
    timeText.trim() && time === null
      ? t('Enter a time like 22:00.')
      : day && !timeText.trim()
        ? t('Enter a time like 22:00.')
        : ''

  const report = (nextDay: string, nextTime: string | null) =>
    onChange(nextDay && nextTime ? `${nextDay}T${nextTime}` : '')

  return (
    <span className="date-time">
      <DateInput
        aria-label={t('Date')}
        value={day}
        required={required || Boolean(timeText.trim())}
        onChange={(next) => {
          setDay(next)
          report(next, time)
        }}
      />
      <input
        inputMode="numeric"
        placeholder={t('hh:mm')}
        autoComplete="off"
        aria-label={t('Time')}
        required={required}
        value={timeText}
        ref={(input) => input?.setCustomValidity(timeProblem)}
        onChange={(e) => {
          setTimeText(e.target.value)
          report(day, parseTime(e.target.value))
        }}
        onBlur={() => {
          if (time) setTimeText(time)
        }}
      />
    </span>
  )
}
