import { z } from 'zod'

export const loginFormSchema = z.object({
  email: z.string().min(1, 'メールアドレスは必須です'),
  password: z.string().min(1, 'パスワードは必須です'),
})

export type LoginFormValues = z.infer<typeof loginFormSchema>

export const registerFormSchema = z.object({
  email: z.email('メールアドレスの形式が正しくありません'),
  displayName: z
    .string()
    .trim()
    .min(1, '表示名は必須です')
    .max(100, '表示名は100文字以内で入力してください'),
  password: z.string().min(8, 'パスワードは8文字以上で入力してください'),
})

export type RegisterFormValues = z.infer<typeof registerFormSchema>
