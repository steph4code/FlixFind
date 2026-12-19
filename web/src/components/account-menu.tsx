import { useNavigate } from '@tanstack/react-router'
import { LogOut } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/dropdown-menu'
import { Tooltip } from '@/components/tooltip'
import { useCurrentUser, useSignOut } from '@/lib/auth/use-current-user'

function Avatar({ initial }: { initial?: string }) {
  return (
    <span
      aria-hidden="true"
      className="inline-flex size-touch shrink-0 items-center justify-center rounded-full bg-lagoon text-lg font-bold text-white"
    >
      {initial ?? '·'}
    </span>
  )
}

/**
 * The avatar button in the signed-in header. It opens a panel with the person's name and email and
 * a Log out item. It reads who is signed in itself.
 */
export function AccountMenu() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { data: user } = useCurrentUser()
  const signOut = useSignOut()
  const { email, name } = user ?? {}
  const initial =
    (name ?? email)?.trim().charAt(0).toLocaleUpperCase() || undefined

  return (
    <DropdownMenu>
      <Tooltip
        content={t('appHeader.account', {
          email: email ?? t('appHeader.accountUnknown'),
        })}
      >
        <DropdownMenuTrigger
          aria-label={t('appHeader.accountMenu')}
          className="rounded-full"
        >
          <Avatar initial={initial} />
        </DropdownMenuTrigger>
      </Tooltip>
      <DropdownMenuContent>
        <DropdownMenuLabel className="flex items-center gap-3">
          <Avatar initial={initial} />
          <span className="flex min-w-0 flex-col">
            {name ? (
              <span className="truncate font-semibold">{name}</span>
            ) : null}
            <span
              className={
                name ? 'truncate text-sm font-normal text-haze' : 'truncate'
              }
            >
              {email ?? t('appHeader.accountUnknown')}
            </span>
          </span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem
          disabled={signOut.isPending}
          onSelect={() =>
            signOut.mutate(undefined, {
              onSuccess: () => void navigate({ to: '/' }),
            })
          }
        >
          <LogOut aria-hidden="true" className="size-4" />
          {t('appHeader.logOut')}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
