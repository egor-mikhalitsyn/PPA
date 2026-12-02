import { createContext } from 'react';
import type { User } from './api';
export const Auth = createContext<{ user: User | null; setUser: (user: User | null) => void }>({ user: null, setUser: () => {} });
