import { useEffect, useState } from 'react'
import { useRouter, useSearch } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { Card, CardContent } from '@/components/card'
import { FormAlert } from '@/components/form-alert'
import { Link } from '@/components/link'
import { Logo } from '@/components/logo'
import { Separator } from '@/components/separator'
import { authErrorKey, GENERIC_AUTH_ERROR_KEY } from '@/lib/auth/errors'
import { safeRedirect } from '@/lib/auth/redirect'
import { useCurrentUser } from '@/lib/auth/use-current-user'
import { useConfirmSignUp, useResendCode, useSignIn } from '../api/mutations'
import type { SignInValues } from '../schemas'
import { ConfirmCodeForm } from './confirm-code-form'
import { SignInForm } from './sign-in-form'
import { SocialButtons } from './social-buttons'
import { useSocialSignIn } from '../hooks/use-social-sign-in'

// Cognito answers a wrong password and an unknown email the same way on purpose, so the message does too.
const SIGN_IN_ERRORS = {
  NotAuthorizedException: 'signIn.errors.invalid',
  UserNotFoundException: 'signIn.errors.invalid',
  PasswordResetRequiredException: 'signIn.errors.resetRequired',
}

/** Sign in with email and password. An email that was never confirmed gets a code to enter first. */
export function SignInPage() {
  const { t } = useTranslation()
  const router = useRouter()
  // Where the guard (or an expired session) was taking the person; only paths on this site are used.
  const redirectTo = safeRedirect(useSearch({ from: '/sign-in' }).redirect)
  const { data: user } = useCurrentUser()
  // Set when the account still needs its emailed code. The password is kept only to sign in once that's done.
  const [pending, setPending] = useState<SignInValues | null>(null)

  const signIn = useSignIn()
  const confirm = useConfirmSignUp()
  const resend = useResendCode()

  const goOn = () => void router.history.replace(redirectTo)
  const social = useSocialSignIn(goOn, redirectTo)

  // Anyone already signed in has nothing to do here.
  useEffect(() => {
    if (user) router.history.replace(redirectTo)
  }, [user, router, redirectTo])

  const errorText = (error: Error | null) => {
    if (!error) return undefined
    const key = authErrorKey(error, SIGN_IN_ERRORS)
    return t(key === GENERIC_AUTH_ERROR_KEY ? 'signIn.errors.generic' : key)
  }

  const submit = (values: SignInValues) =>
    signIn.mutate(values, {
      onSuccess: ({ status }) => {
        if (status === 'signedIn') goOn()
        else setPending(values)
      },
    })

  return (
    <>
      <header className="border-b border-line bg-ink-header">
        <div className="mx-auto flex max-w-6xl items-center px-6 py-2">
          <Logo />
        </div>
      </header>
      <main className="mx-auto flex max-w-md flex-col gap-8 px-6 py-12">
        <div className="flex flex-col gap-3">
          <h1 className="text-4xl leading-[1.05] font-extrabold tracking-tight text-white sm:text-5xl">
            {t('signIn.title')}
          </h1>
          <p className="text-lg text-haze">{t('signIn.intro')}</p>
        </div>

        <Card>
          <CardContent className="flex flex-col gap-6">
            {pending ? (
              <ConfirmCodeForm
                email={pending.email}
                isPending={confirm.isPending || signIn.isPending}
                isResending={resend.isPending}
                resent={resend.isSuccess}
                error={errorText(confirm.error ?? resend.error ?? signIn.error)}
                onSubmit={({ code }) =>
                  confirm.mutate(
                    { email: pending.email, code },
                    // The email is confirmed now, so the password the person typed will work.
                    { onSuccess: () => submit(pending) },
                  )
                }
                onResend={() => resend.mutate({ email: pending.email })}
                onChangeEmail={() => {
                  confirm.reset()
                  resend.reset()
                  signIn.reset()
                  setPending(null)
                }}
              />
            ) : (
              <>
                <SocialButtons
                  onSelect={social.start}
                  disabled={signIn.isPending}
                />
                {social.error ? <FormAlert>{social.error}</FormAlert> : null}
                <Separator>{t('signIn.social.divider')}</Separator>
                <SignInForm
                  onSubmit={submit}
                  isPending={signIn.isPending}
                  error={errorText(signIn.error)}
                />
              </>
            )}
          </CardContent>
        </Card>

        <p className="text-center text-haze">
          {t('signIn.newHere')}{' '}
          <Link to="/" className="font-medium">
            {t('signIn.create')}
          </Link>
        </p>
      </main>
    </>
  )
}
