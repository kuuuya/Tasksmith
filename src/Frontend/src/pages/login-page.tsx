import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { login } from '../features/auth/api'
import { loginFormSchema, type LoginFormValues } from '../features/auth/auth-form-schema'
import { ApiError } from '../shared/api/api-client'
import { useAuth } from '../shared/auth/auth-context'

export function LoginPage() {
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const [apiError, setApiError] = useState<string | null>(null)

  const {
    register: registerField,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginFormSchema),
    defaultValues: { email: '', password: '' },
  })

  const submit = handleSubmit(async (values) => {
    setApiError(null)
    try {
      const auth = await login(values)
      signIn({
        token: auth.token,
        user: { userId: auth.userId, email: auth.email, displayName: auth.displayName },
      })
      navigate('/')
    } catch (error) {
      setApiError(
        error instanceof ApiError && error.status === 401
          ? 'メールアドレスまたはパスワードが正しくありません'
          : 'ログインに失敗しました。時間をおいて再度お試しください',
      )
    }
  })

  return (
    <main className="auth-page">
      <h1>FableTodo</h1>
      <form className="auth-form" onSubmit={submit} noValidate>
        <h2>ログイン</h2>

        <div className="task-form-field">
          <label htmlFor="login-email">メールアドレス</label>
          <input id="login-email" type="email" {...registerField('email')} />
          {errors.email && <p role="alert">{errors.email.message}</p>}
        </div>

        <div className="task-form-field">
          <label htmlFor="login-password">パスワード</label>
          <input id="login-password" type="password" {...registerField('password')} />
          {errors.password && <p role="alert">{errors.password.message}</p>}
        </div>

        {apiError && <p role="alert">{apiError}</p>}

        <button type="submit" disabled={isSubmitting}>
          ログイン
        </button>

        <p className="auth-switch">
          アカウントをお持ちでない場合は <Link to="/register">新規登録</Link>
        </p>
      </form>
    </main>
  )
}
