import { useId } from 'react'

import { ErrorNote, QueryResult } from '@/components'
import type { PlatformRole } from '@/features/auth'
import { t } from '@/lib/i18n'

import { type StaffMember, useSetStaffRole, useStaffMembers } from '../api/platform'
import { AddStaffForm } from './AddStaffForm'

type StaffPanelProps = {
  /** The signed-in viewer's email address. */
  viewerEmail: string
}

const ROLES: { value: PlatformRole; label: string }[] = [
  { value: 'None', label: 'Remove' },
  { value: 'Staff', label: 'Staff' },
  { value: 'Administrator', label: 'Administrator' },
]

/** The platform's staff. Only the default administrator can make or remove other administrators. */
export function StaffPanel({ viewerEmail }: StaffPanelProps) {
  const staff = useStaffMembers()
  const setRole = useSetStaffRole()

  return (
    <section aria-label={t('Staff')} className="stack">
      <QueryResult query={staff}>
        {(members) => {
          const viewerIsDefault = members.some(
            (member) => member.isDefault && member.email.toLowerCase() === viewerEmail.toLowerCase(),
          )
          return (
            <ul className="list">
              {members.map((member) => (
                <StaffRow
                  key={member.id}
                  member={member}
                  canGrantAdministrator={viewerIsDefault}
                  busy={setRole.isPending}
                  onChange={(role) => setRole.mutate({ id: member.id, role })}
                />
              ))}
            </ul>
          )
        }}
      </QueryResult>
      <ErrorNote error={setRole.error} />
      <h2>{t('Add a staff member')}</h2>
      <AddStaffForm />
    </section>
  )
}

type StaffRowProps = {
  member: StaffMember
  canGrantAdministrator: boolean
  busy: boolean
  onChange: (role: PlatformRole) => void
}

function StaffRow({ member, canGrantAdministrator, busy, onChange }: StaffRowProps) {
  const selectId = useId()
  // Only the default administrator may touch administrators; nobody may touch the default one.
  const locked = member.isDefault || (member.role === 'Administrator' && !canGrantAdministrator)
  return (
    <li className="panel spread">
      <div>
        <strong>{member.name}</strong>
        <p className="muted">{member.email}</p>
      </div>
      {member.isDefault ? (
        <span className="muted">{t('Default administrator')}</span>
      ) : (
        <div>
          <label htmlFor={selectId} className="visually-hidden">
            {t('Role of {name}', { name: member.name })}
          </label>
          <select
            id={selectId}
            value={member.role}
            disabled={busy || locked}
            onChange={(event) => onChange(event.target.value as PlatformRole)}
          >
            {ROLES.map((role) => (
              <option
                key={role.value}
                value={role.value}
                disabled={role.value === 'Administrator' && !canGrantAdministrator}
              >
                {t(role.label)}
              </option>
            ))}
          </select>
        </div>
      )}
    </li>
  )
}
