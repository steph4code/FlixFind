import { fetchAuthSession } from 'aws-amplify/auth'

/** The signed-in user's access token, or undefined when signed out. Amplify stores and refreshes it. */
export async function getAccessToken(): Promise<string | undefined> {
  try {
    const { tokens } = await fetchAuthSession()
    return tokens?.accessToken.toString()
  } catch {
    return undefined
  }
}
