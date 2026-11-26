import { useState } from 'react'

import { Loading } from '@/components'
import { useMe } from '@/features/auth'
import { t } from '@/lib/i18n'
import { NotFoundPage } from '@/routes/NotFoundPage'

import { OrganisationsPanel } from '../components/OrganisationsPanel'
import { RequestsPanel } from '../components/RequestsPanel'
import { StaffPanel } from '../components/StaffPanel'

type Tab = 'requests' | 'organisations' | 'staff'

/** Where MyTickets' own staff answer requests to start organisations, suspend them, and (administrators) manage staff. */
export function PlatformPage() {
  const me = useMe()
  const [tab, setTab] = useState<Tab>('requests')

  if (me.isPending) return <Loading />
  if (!me.data || me.data.platformRole === 'None') return <NotFoundPage />

  const tabs: { key: Tab; label: string }[] = [
    { key: 'requests', label: t('Requests') },
    { key: 'organisations', label: t('Organisations') },
    ...(me.data.platformRole === 'Administrator' ? [{ key: 'staff' as const, label: t('Staff') }] : []),
  ]

  return (
    <main>
      <h1>{t('Platform')}</h1>
      <nav className="tabs" aria-label={t('Platform')}>
        {tabs.map(({ key, label }) => (
          <button
            key={key}
            type="button"
            className={tab === key ? 'tab active' : 'tab'}
            aria-current={tab === key ? 'page' : undefined}
            onClick={() => setTab(key)}
          >
            {label}
          </button>
        ))}
      </nav>
      {tab === 'requests' && <RequestsPanel />}
      {tab === 'organisations' && <OrganisationsPanel />}
      {tab === 'staff' && <StaffPanel viewerEmail={me.data.email} />}
    </main>
  )
}
