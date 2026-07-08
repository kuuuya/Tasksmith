import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { register } from '../features/auth/api'
import { registerFormSchema, type RegisterFormValues } from '../features/auth/auth-form-schema'
import { ApiError } from '../shared/api/api-client'
import { useAuth } from '../shared/auth/auth-context'

export function RegisterPage() {
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const [apiError, setApiError] = useState<string | null>(null)

  const {
    register: registerField,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerFormSchema),
    defaultValues: { email: '', displayName: '', password: '' },
  })

  const submit = handleSubmit(async (values) => {
    setApiError(null)
    try {
      const auth = await register(values)
      signIn({
        token: auth.token,
        user: { userId: auth.userId, email: auth.email, displayName: auth.displayName },
      })
      navigate('/')
    } catch (error) {
      setApiError(
        error instanceof ApiError && error.status === 409
          ? 'このメールアドレスは既に登録されています'
          : '登録に失敗しました。時間をおいて再度お試しください',
      )
    }
  })

  return (
    <main className="auth-page">
      <h1>Tasksmith</h1>
      <form className="auth-form" onSubmit={submit} noValidate>
        <h2>新規登録</h2>

        <div className="task-form-field">
          <label htmlFor="register-email">メールアドレス</label>
          <input id="register-email" type="email" {...registerField('email')} />
          {errors.email && <p role="alert">{errors.email.message}</p>}
        </div>

        <div className="task-form-field">
          <label htmlFor="register-display-name">表示名</label>
          <input id="register-display-name" type="text" {...registerField('displayName')} />
          {errors.displayName && <p role="alert">{errors.displayName.message}</p>}
        </div>

        <div className="task-form-field">
          <label htmlFor="register-password">パスワード</label>
          <input id="register-password" type="password" {...registerField('password')} />
          {errors.password && <p role="alert">{errors.password.message}</p>}
        </div>

        {apiError && <p role="alert">{apiError}</p>}

        <button type="submit" disabled={isSubmitting}>
          登録する
        </button>

        <p className="auth-switch">
          既にアカウントをお持ちの場合は <Link to="/login">ログイン</Link>
        </p>
      </form>
    </main>
  )
}
